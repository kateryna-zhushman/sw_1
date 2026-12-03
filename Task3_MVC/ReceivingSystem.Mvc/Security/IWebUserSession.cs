using ReceivingSystem.Bll.Dto;

namespace ReceivingSystem.Mvc.Security;

/// <summary>
/// Сесія користувача вебзастосунку: стан зберігається в cookie автентифікації браузера.
/// </summary>
public interface IWebUserSession
{
    UserDto? CurrentUser { get; }
    bool IsAuthenticated { get; }
    Task SignInAsync(UserDto user, bool isPersistent);
    Task SignOutAsync();
}
