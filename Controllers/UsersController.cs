using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Task_5.Controllers;

public class UsersController : Controller
{
    [Authorize]
    public IActionResult Index()
    {
        return Content("Users page placeholder — you are signed in.");
    }
}