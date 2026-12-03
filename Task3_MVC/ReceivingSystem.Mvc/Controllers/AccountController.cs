using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReceivingSystem.Bll.Services;
using ReceivingSystem.Mvc.Models;
using ReceivingSystem.Mvc.Security;

namespace ReceivingSystem.Mvc.Controllers;

public class AccountController(IAuthService authService, IWebUserSession userSession, ILogger<AccountController> logger)
    : Controller
{
    // GET /Account/Login?ReturnUrl=%2FReceipts%2FCreate — сюди [Authorize] перенаправляє анонімного користувача
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl)
    {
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

        var user = authService.ValidateCredentials(model.Username, model.Password);
        if (user == null)
        {
            // У журнал — логін, але ніколи не пароль. Серія таких записів може означати підбір пароля
            logger.LogWarning("Failed login attempt for {User}", model.Username);
            // Одне повідомлення для «немає такого логіна» і «неправильний пароль»
            ModelState.AddModelError(string.Empty, "Неправильний логін або пароль.");
            return View(model);
        }

        await userSession.SignInAsync(user, model.RememberMe);
        logger.LogInformation("User {User} (id {UserId}, role {Role}) signed in", user.Username, user.Id, user.RoleName);
        TempData["StatusMessage"] = $"Вітаємо, {user.Username}!";
        return RedirectToLocal(model.ReturnUrl);
    }

    // POST /Account/Logout — тільки POST з токеном: інакше чужа сторінка могла б розлогінити користувача посиланням
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var name = User.Identity?.Name;
        await userSession.SignOutAsync();
        logger.LogInformation("User {User} signed out", name);
        TempData["StatusMessage"] = "Ви вийшли із системи.";
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    // GET /Account/AccessDenied?ReturnUrl=... — сюди cookie-схема перенаправляє користувача без потрібної ролі.
    // Саму спробу вже записав у журнал LoggingAuthorizationResultHandler
    [AllowAnonymous]
    public IActionResult AccessDenied(string? returnUrl)
    {
        var user = userSession.CurrentUser;
        return View(new AccessDeniedViewModel
        {
            Username = user?.Username ?? "гість",
            Role = user?.RoleName ?? string.Empty,
            ReturnUrl = returnUrl
        });
    }

    // Захист від відкритого перенаправлення: лише адреси нашого сайту
    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(HomeController.Index), "Home");
    }
}
