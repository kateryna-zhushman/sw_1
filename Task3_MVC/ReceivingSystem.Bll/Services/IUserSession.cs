using ReceivingSystem.Bll.Dto;

namespace ReceivingSystem.Bll.Services;

/// <summary>
/// Сесія користувача настільного застосунку: хто зараз увійшов. Реєструється в DI як Singleton.
/// </summary>
public interface IUserSession
{
    UserDto? CurrentUser { get; }
    bool IsAuthenticated { get; }

    void SignIn(UserDto user);
    void SignOut();

    /// <summary>Сповіщає про вхід або вихід (ViewModel оновлює доступні дії).</summary>
    event EventHandler? Changed;
}
