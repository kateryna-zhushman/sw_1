namespace ReceivingSystem.Mvc.Models;

public class AccessDeniedViewModel
{
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? ReturnUrl { get; set; }
}
