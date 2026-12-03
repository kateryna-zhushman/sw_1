using ReceivingSystem.Bll.Security;

namespace ReceivingSystem.Bll.Services;

/// <summary>
/// Демонстраційні облікові записи. Дані зберігаються в пам'яті, тому створюються під час кожного запуску.
/// </summary>
public static class DemoUsers
{
    public static readonly (string Login, string Password, string Role)[] All =
    [
        ("admin", "admin123", RoleNames.Admin),
        ("receiver", "receiver123", RoleNames.Receiver),
        ("viewer", "viewer123", RoleNames.Viewer)
    ];

    public static void Seed(IAuthService auth)
    {
        var existing = auth.GetUsers().Select(u => u.Username).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (login, password, role) in All)
        {
            if (!existing.Contains(login))
            {
                auth.CreateUser(login, password, role);
            }
        }
    }
}
