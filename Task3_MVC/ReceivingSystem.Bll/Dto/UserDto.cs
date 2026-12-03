namespace ReceivingSystem.Bll.Dto;

/// <summary>
/// Користувач без хеша й солі пароля: їх BL назовні не віддає.
/// </summary>
public class UserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
}
