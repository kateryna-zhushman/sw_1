using System.ComponentModel.DataAnnotations;

namespace ReceivingSystem.Mvc.Models;

/// <summary>Документ приймання для списку, сторінки деталей і підтвердження видалення.</summary>
public class ReceiptDisplayViewModel
{
    public int Id { get; set; }

    [Display(Name = "Товар")]
    public string Product { get; set; } = string.Empty;

    [Display(Name = "Категорія")]
    public string Category { get; set; } = string.Empty;

    [Display(Name = "Кількість")]
    public int Quantity { get; set; }

    [Display(Name = "Дата приймання")]
    [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
    public DateTime ReceivedAt { get; set; }

    [Display(Name = "Постачальник")]
    public string Supplier { get; set; } = string.Empty;

    [Display(Name = "№ накладної")]
    public string InvoiceNumber { get; set; } = string.Empty;

    [Display(Name = "Примітка")]
    public string? Note { get; set; }

    [Display(Name = "Прийняв")]
    public string ReceivedBy { get; set; } = string.Empty;
}
