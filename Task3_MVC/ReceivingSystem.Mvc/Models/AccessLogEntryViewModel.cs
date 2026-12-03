using System.ComponentModel.DataAnnotations;

namespace ReceivingSystem.Mvc.Models;

public class AccessLogEntryViewModel
{
    [Display(Name = "Час (UTC)")]
    [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm:ss}")]
    public DateTime OccurredAtUtc { get; set; }

    [Display(Name = "Користувач")]
    public string Username { get; set; } = string.Empty;

    [Display(Name = "Ролі")]
    public string Roles { get; set; } = string.Empty;

    [Display(Name = "Метод")]
    public string Method { get; set; } = string.Empty;

    [Display(Name = "Адреса")]
    public string Path { get; set; } = string.Empty;

    [Display(Name = "IP")]
    public string? IpAddress { get; set; }
}
