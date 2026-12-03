namespace ReceivingSystem.Dal.Models;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public int RoleId { get; set; }

    // Хеш і сіль пароля (PBKDF2, Base64). Сам пароль ніде не зберігається
    public string PasswordHash { get; set; } = string.Empty;
    public string PasswordSalt { get; set; } = string.Empty;
}
