using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Task_5.Data;
using Task_5.Models;

namespace Task_5.Controllers;

[Authorize]
public class UsersController : Controller
{
    private readonly AppDbContext _db;

    public UsersController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string sort = "lastseen", string dir = "desc")
    {
        var sortKey = (sort ?? string.Empty).ToLowerInvariant();
        if (sortKey is not ("name" or "email" or "status" or "lastseen"))
        {
            sortKey = "lastseen";
        }

        var ascending = string.Equals(dir, "asc", StringComparison.OrdinalIgnoreCase);

        var query = _db.Users.AsNoTracking();

        query = (sortKey, ascending) switch
        {
            ("name", true) => query.OrderBy(u => u.Name).ThenBy(u => u.Email),
            ("name", false) => query.OrderByDescending(u => u.Name).ThenBy(u => u.Email),

            ("email", true) => query.OrderBy(u => u.Email),
            ("email", false) => query.OrderByDescending(u => u.Email),

            ("status", true) => query.OrderBy(u => u.Status).ThenBy(u => u.Name),
            ("status", false) => query.OrderByDescending(u => u.Status).ThenBy(u => u.Name),

            ("lastseen", true) => query.OrderBy(u => u.LastSeenAt == null)
                .ThenBy(u => u.LastSeenAt)
                .ThenBy(u => u.Name),

            _ => query.OrderBy(u => u.LastSeenAt == null)
                .ThenByDescending(u => u.LastSeenAt)
                .ThenBy(u => u.Name)
        };

        var users = await query
            .Select(u => new UserRowViewModel
            {
                Id = u.Id,
                Name = u.Name,
                Email = u.Email,
                Status = u.Status,
                LastSeenAt = u.LastSeenAt
            })
            .ToListAsync();

        return View(new UsersIndexViewModel
        {
            Users = users,
            Sort = sortKey,
            Dir = ascending ? "asc" : "desc"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Block(Guid[]? ids)
    {
        if (ids is null || ids.Length == 0)
        {
            TempData["Warning"] = "No users selected.";
            return RedirectToAction(nameof(Index));
        }

        // Note: already blocked users are left as is; the current user may block themselves too.
        var users = await _db.Users.Where(u => ids.Contains(u.Id)).ToListAsync();
        if (users.Count == 0)
        {
            TempData["Warning"] = "No users were blocked. The selected users no longer exist.";
            return RedirectToAction(nameof(Index));
        }

        var toBlock = users.Where(u => u.Status != UserStatus.Blocked).ToList();
        var skipped = users.Count - toBlock.Count;

        if (toBlock.Count == 0)
        {
            TempData["Warning"] = $"No users were blocked. {skipped} selected user(s) are already blocked.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var user in toBlock)
        {
            user.Status = UserStatus.Blocked;
        }

        await _db.SaveChangesAsync();

        if (skipped > 0)
        {
            TempData["Warning"] = $"{toBlock.Count} user(s) blocked. {skipped} already blocked user(s) were skipped.";
        }
        else
        {
            TempData["Success"] = $"{toBlock.Count} user(s) blocked.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unblock(Guid[]? ids)
    {
        if (ids is null || ids.Length == 0)
        {
            TempData["Warning"] = "No users selected.";
            return RedirectToAction(nameof(Index));
        }

        var users = await _db.Users.Where(u => ids.Contains(u.Id)).ToListAsync();
        if (users.Count == 0)
        {
            TempData["Warning"] = "No users were unblocked. The selected users no longer exist.";
            return RedirectToAction(nameof(Index));
        }

        var toUnblock = users.Where(u => u.Status == UserStatus.Blocked).ToList();
        var skipped = users.Count - toUnblock.Count;

        if (toUnblock.Count == 0)
        {
            TempData["Warning"] = $"No users were unblocked. {skipped} selected user(s) are not blocked.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var user in toUnblock)
        {
            // NOTE: restore Active if the email was confirmed, otherwise Unverified.
            user.Status = user.EmailVerifiedAt != null ? UserStatus.Active : UserStatus.Unverified;
        }

        await _db.SaveChangesAsync();

        if (skipped > 0)
        {
            TempData["Warning"] = $"{toUnblock.Count} user(s) unblocked. {skipped} user(s) were not blocked and were skipped.";
        }
        else
        {
            TempData["Success"] = $"{toUnblock.Count} user(s) unblocked.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid[]? ids)
    {
        if (ids is null || ids.Length == 0)
        {
            TempData["Warning"] = "No users selected.";
            return RedirectToAction(nameof(Index));
        }

        var requested = ids.Distinct().Count();
        var users = await _db.Users.Where(u => ids.Contains(u.Id)).ToListAsync();
        if (users.Count == 0)
        {
            TempData["Warning"] = "No users were deleted. The selected users no longer exist.";
            return RedirectToAction(nameof(Index));
        }

        // IMPORTANT: deleted users are physically removed from the database, not marked.
        _db.Users.RemoveRange(users);
        await _db.SaveChangesAsync();

        var missing = requested - users.Count;
        if (missing > 0)
        {
            TempData["Warning"] = $"{users.Count} user(s) deleted. {missing} user(s) were not found.";
        }
        else
        {
            TempData["Success"] = $"{users.Count} user(s) deleted.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUnverified(Guid[]? ids)
    {
        if (ids is null || ids.Length == 0)
        {
            TempData["Warning"] = "No users selected.";
            return RedirectToAction(nameof(Index));
        }

        var requested = ids.Distinct().Count();
        var users = await _db.Users.Where(u => ids.Contains(u.Id)).ToListAsync();
        if (users.Count == 0)
        {
            TempData["Warning"] = "No unverified users were deleted. The selected users no longer exist.";
            return RedirectToAction(nameof(Index));
        }

        // IMPORTANT: only selected users with status Unverified are deleted.
        // NOTE: selected Active/Blocked users are skipped and left untouched.
        var unverified = users.Where(u => u.Status == UserStatus.Unverified).ToList();
        var skipped = users.Count - unverified.Count;
        var missing = requested - users.Count;

        if (unverified.Count == 0)
        {
            var message = $"No unverified users were deleted. {skipped} user(s) were skipped.";
            if (missing > 0)
            {
                message += $" {missing} user(s) were not found.";
            }

            TempData["Warning"] = message;
            return RedirectToAction(nameof(Index));
        }

        _db.Users.RemoveRange(unverified);
        await _db.SaveChangesAsync();

        if (skipped > 0 || missing > 0)
        {
            var message = $"{unverified.Count} unverified user(s) deleted.";
            if (skipped > 0)
            {
                message += $" {skipped} user(s) were skipped.";
            }

            if (missing > 0)
            {
                message += $" {missing} user(s) were not found.";
            }

            TempData["Warning"] = message;
        }
        else
        {
            TempData["Success"] = $"{unverified.Count} unverified user(s) deleted.";
        }

        return RedirectToAction(nameof(Index));
    }
}