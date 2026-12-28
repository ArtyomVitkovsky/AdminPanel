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
}