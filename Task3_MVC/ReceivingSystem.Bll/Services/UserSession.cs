using ReceivingSystem.Bll.Dto;

namespace ReceivingSystem.Bll.Services;

public class UserSession : IUserSession
{
    public UserDto? CurrentUser { get; private set; }

    public bool IsAuthenticated => CurrentUser != null;

    public event EventHandler? Changed;

    public void SignIn(UserDto user)
    {
        CurrentUser = user ?? throw new ArgumentNullException(nameof(user));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SignOut()
    {
        CurrentUser = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
