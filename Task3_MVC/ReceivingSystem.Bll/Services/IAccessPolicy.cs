using ReceivingSystem.Bll.Dto;

namespace ReceivingSystem.Bll.Services;

/// <summary>
/// Права ролей у бізнес-логіці: що може робити користувач.
/// UI ховає й вимикає недоступні дії, а ViewModel додатково перевіряє право перед викликом сервісу.
/// </summary>
public interface IAccessPolicy
{
    bool CanView(UserDto? user);
    bool CanReceive(UserDto? user);
    bool CanDelete(UserDto? user);
}
