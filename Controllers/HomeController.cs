using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Task_5.Models;

namespace Task_5.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Users");
        }

        // Note: reason=signin tells the login page to explain why the user was redirected.
        return RedirectToAction("Login", "Account", new { reason = "signin" });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}