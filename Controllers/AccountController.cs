using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Task_5.Data;
using Task_5.Models;
using Task_5.Services;

namespace Task_5.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _db;
    private readonly PasswordHasher<User> _hasher = new();
    private readonly EmailQueue _emailQueue;
    private readonly EmailOptions _emailOptions;

    public AccountController(AppDbContext db, EmailQueue emailQueue, IOptions<EmailOptions> emailOptions)
    {
        _db = db;
        _emailQueue = emailQueue;
        _emailOptions = emailOptions.Value;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim().ToLowerInvariant();

        var user = new User
        {
            Name = model.Name.Trim(),
            Email = email,
            Status = UserStatus.Unverified,
            RegisteredAt = DateTime.UtcNow,
            VerificationToken = IdGenerator.getUniqIdValue()
        };
        user.PasswordHash = _hasher.HashPassword(user, model.Password);

        // Important: duplicate emails are rejected by the database unique index (SQLSTATE 23505).
        // Note: the user is created immediately and the confirmation email is queued in the background.
        _db.Users.Add(user);
        try
        {
            await _db.SaveChangesAsync();

            // Note: use the configured public URL; if it still points to localhost on a real host,
            // fall back to the current request host so confirmation links work after deployment.
            var baseUrl = _emailOptions.PublicBaseUrl;
            if (string.IsNullOrWhiteSpace(baseUrl) ||
                (!Request.Host.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) &&
                 baseUrl.Contains("localhost", StringComparison.OrdinalIgnoreCase)))
            {
                baseUrl = $"{Request.Scheme}://{Request.Host}";
            }

            var link = $"{baseUrl.TrimEnd('/')}/confirm-email?token={user.VerificationToken}";
            _emailQueue.Enqueue(EmailTemplates.Confirmation(user.Email, user.Name, link));
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            ModelState.AddModelError(nameof(model.Email), "A user with this email is already registered");
            return View(model);
        }

        TempData["Success"] = "Registration successful! Please check your Email to verify your account";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? reason = null, string? returnUrl = null)
    {
        // Note: explain why the user was redirected to the login page.
        if (reason == "inactive")
        {
            TempData["Warning"] = "Your account was blocked or deleted. Please sign in again";
        }
        else if (reason == "signin")
        {
            TempData["Warning"] = "Please sign in to continue.";
        }
        else if (!string.IsNullOrWhiteSpace(returnUrl))
        {
            TempData["Warning"] = "Please sign in to access that page.";
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        var verify = _hasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);
        if (verify == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        // Important: blocked users cannot sign in, but unverified users can.
        if (user.Status == UserStatus.Blocked)
        {
            ModelState.AddModelError(string.Empty, "Your account is blocked. Please contact an administrator.");
            return View(model);
        }

        user.LastLoginAt = DateTime.UtcNow;
        user.LastSeenAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Email, user.Email)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        var props = new AuthenticationProperties { IsPersistent = model.RememberMe };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            props);

        // Note: if the user came from a protected page, return them to that local URL.
        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Users");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmEmail(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return View(new ConfirmEmailViewModel
            {
                Message = "Invalid or expired confirmation link.",
                IsSuccess = false
            });
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.VerificationToken == token);
        if (user is null)
        {
            return View(new ConfirmEmailViewModel
            {
                Message = "Invalid or expired confirmation link.",
                IsSuccess = false
            });
        }

        user.EmailVerifiedAt ??= DateTime.UtcNow;

        // Note: clicking the link changes Unverified to Active, but Blocked stays Blocked.
        // Nota bene: the token is cleared after use so the link cannot be reused.
        string message;
        if (user.Status == UserStatus.Blocked)
        {
            message = "Your email is confirmed, but your account is blocked.";
        }
        else
        {
            user.Status = UserStatus.Active;
            message = "Your email has been confirmed. You can now sign in.";
        }

        user.VerificationToken = null;
        await _db.SaveChangesAsync();

        return View(new ConfirmEmailViewModel
        {
            Message = message,
            IsSuccess = user.Status != UserStatus.Blocked
        });
    }
}
