using System.ComponentModel.DataAnnotations;

namespace ReceivingSystem.Mvc.Models;

public class LoginViewModel
{
    [Display(Name = "Логін")]
    [Required(ErrorMessage = "Введіть логін.")]
    public string Username { get; set; } = string.Empty;

    [Display(Name = "Пароль")]
    [Required(ErrorMessage = "Введіть пароль.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Запам'ятати мене")]
    public bool RememberMe { get; set; }

    // Куди повернутися після входу: /Account/Login?ReturnUrl=...
    public string? ReturnUrl { get; set; }
}
