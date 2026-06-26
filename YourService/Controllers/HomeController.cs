using Microsoft.AspNetCore.Mvc;
using YourService.Models;

namespace YourService.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Account");

            var roleInt = HttpContext.Session.GetInt32("UserRole");
            var role = roleInt.HasValue ? (Role)roleInt.Value : Role.Client;

            return role switch
            {
                Role.Client => RedirectToAction("Orders", "Client"),
                Role.Master => RedirectToAction("Orders", "Master"),
                Role.Manager => RedirectToAction("Orders", "Manager"),
                _ => RedirectToAction("Login", "Account")
            };
        }
    }
}
