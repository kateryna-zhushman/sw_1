using ReceivingSystem.Bll.Services;

namespace ReceivingSystem.Mvc.Data;

/// <summary>
/// Створює демонстраційних користувачів (список — у BLL, ReceivingSystem.Bll.Services.DemoUsers).
/// </summary>
public static class DemoUserSeeder
{
    public static void Seed(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        DemoUsers.Seed(scope.ServiceProvider.GetRequiredService<IAuthService>());
    }
}
