using ReceivingSystem.Bll.Security;

namespace ReceivingSystem.Mvc.Security;

/// <summary>
/// Ролі для [Authorize(Roles = ...)] і представлень. Атрибут приймає лише const, тому тут константи.
/// Кілька ролей через кому означають «будь-яка з них».
/// </summary>
public static class AppRoles
{
    public const string Admin = RoleNames.Admin;
    public const string Receiver = RoleNames.Receiver;
    public const string Viewer = RoleNames.Viewer;

    // Приймати й редагувати документи можуть приймальник і адміністратор
    public const string ReceiverOrAdmin = Receiver + "," + Admin;
}
