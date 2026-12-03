using ReceivingSystem.Bll.Dto;

namespace ReceivingSystem.Bll.Services;

public interface IAuthService
{
    /// <summary>Перевіряє логін і пароль. null — неправильний логін або пароль (без уточнення, що саме).</summary>
    UserDto? ValidateCredentials(string username, string password);

    /// <summary>Створює користувача з роллю. Порушені правила — BusinessRuleException.</summary>
    int CreateUser(string username, string password, string roleName);

    IEnumerable<UserDto> GetUsers();

    bool IsReceiver(UserDto user);
}
