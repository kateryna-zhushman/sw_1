using ReceivingSystem.Bll.Dto;
using ReceivingSystem.Bll.Security;

namespace ReceivingSystem.Bll.Services;

public class AccessPolicy : IAccessPolicy
{
    // Переглядати журнал можуть усі відомі ролі
    public bool CanView(UserDto? user) =>
        HasRole(user, RoleNames.Viewer) || HasRole(user, RoleNames.Receiver) || HasRole(user, RoleNames.Admin);

    // Приймати й редагувати — приймальник і адміністратор
    public bool CanReceive(UserDto? user) => HasRole(user, RoleNames.Receiver) || HasRole(user, RoleNames.Admin);

    // Видаляти — лише адміністратор
    public bool CanDelete(UserDto? user) => HasRole(user, RoleNames.Admin);

    private static bool HasRole(UserDto? user, string role) =>
        user != null && string.Equals(user.RoleName, role, StringComparison.OrdinalIgnoreCase);
}
