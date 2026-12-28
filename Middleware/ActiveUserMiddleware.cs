using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Task_5.Data;
using Task_5.Models;

namespace Task_5.Middleware;

public sealed class ActiveUserMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ActiveUserMiddleware> _logger;

    private static readonly PathString[] AllowedPrefixes =
    {
        "/Account/Login",
        "/Account/Register",
        "/Account/ConfirmEmail",
        "/lib",
        "/css",
        "/js",
        "/favicon.ico",
        "/Task_5.styles.css",
        "/health"
    };

    public ActiveUserMiddleware(RequestDelegate next, ILogger<ActiveUserMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, AppDbContext db)
    {
        var path = context.Request.Path;

        foreach (var prefix in AllowedPrefixes)
        {
            if (path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase))
            {
                await _next(context);

                return;
            }
        }

        if (context.User.Identity?.IsAuthenticated == true)
        {
            var idValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(idValue, out var id))
            {
                await RedirectToLoginAsync(context);

                return;
            }

            var userInfo = await db.Users.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new { u.Status, u.LastSeenAt })
            .FirstOrDefaultAsync(context.RequestAborted);

            // Important: requirement #5 - a blocked or deleted user is signed out and redirected to Login.
            // Note: Unverified users are allowed to use the application.
            if (userInfo is null || userInfo.Status == UserStatus.Blocked)
            {
                _logger.LogInformation("User {UserId} is missing or blocked; signing out.", id);
                await RedirectToLoginAsync(context);

                return;
            }

            // Nota bene: LastSeenAt is updated at most once per minute to avoid a write on every request.
            var now = DateTime.UtcNow;
            if (userInfo.LastSeenAt is null || now - userInfo.LastSeenAt.Value > TimeSpan.FromMinutes(1))
            {
                await db.Users.Where(u => u.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.LastSeenAt, now), context.RequestAborted);
            }
        }

        await _next(context);
    }

    // Note: clears the auth cookie and redirects to the login page with a reason flag.
    private static async Task RedirectToLoginAsync(HttpContext context)
    {
        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        context.Response.Redirect("/Account/Login?reason=inactive");
    }
}