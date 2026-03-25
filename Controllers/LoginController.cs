using Arbor.Presentation.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Arbor.Controllers;

public class LoginController : Controller
{
    private const string DemoEmail = "admin@arbor.local";
    private const string DemoPassword = "Arbor@123";

    [HttpGet]
    public IActionResult Index()
    {
        ViewData["Title"] = "Login";
        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Index(LoginViewModel vm)
    {
        ViewData["Title"] = "Login";

        if (!ModelState.IsValid)
            return View(vm);

        if (!string.Equals(vm.Email, DemoEmail, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(vm.Password, DemoPassword, StringComparison.Ordinal))
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(vm);
        }

        TempData["SuccessMessage"] = "Login successful.";
        return RedirectToAction("Index", "Item");
    }
}

