using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using ReceivingSystem.Bll.Dto;
using ReceivingSystem.Bll.Services;
using ReceivingSystem.Mvc.Validation;

namespace ReceivingSystem.Mvc.Models;

/// <summary>
/// Форма створення й редагування документа приймання. Містить лише поля, які користувач може змінити:
/// UserId (хто прийняв) береться з cookie, а не з форми.
/// </summary>
public class ReceiptEditViewModel : IValidatableObject
{
    // int? замість int: інакше «не вибрано» прийде як 0, і [Required] нічого не помітить
    [Display(Name = "Товар")]
    [Required(ErrorMessage = "Оберіть товар.")]
    public int? ProductId { get; set; }

    [Display(Name = "Кількість")]
    [Required(ErrorMessage = "Вкажіть кількість.")]
    [Range(ReceiverService.QuantityMin, ReceiverService.QuantityMax, ErrorMessage = "Кількість має бути в межах {1}–{2}.")]
    public int? Quantity { get; set; }

    [Display(Name = "Дата приймання")]
    [Required(ErrorMessage = "Вкажіть дату приймання.")]
    [DataType(DataType.DateTime)]
    [NotInFuture]
    public DateTime? ReceivedAt { get; set; }

    [Display(Name = "Постачальник")]
    [Required(ErrorMessage = "Вкажіть постачальника.")]
    [StringLength(ReceiverService.SupplierMaxLength, MinimumLength = 2, ErrorMessage = "Назва постачальника має містити від {2} до {1} символів.")]
    public string Supplier { get; set; } = string.Empty;

    [Display(Name = "№ накладної")]
    [StringLength(ReceiverService.InvoiceNumberMaxLength, ErrorMessage = "Номер накладної не може бути довшим за {1} символів.")]
    [RegularExpression(@"^[A-Za-zА-Яа-яІіЇїЄєҐґ0-9\-/]+$", ErrorMessage = "Номер накладної може містити лише літери, цифри, «-» і «/».")]
    public string? InvoiceNumber { get; set; }

    [Display(Name = "Примітка")]
    [StringLength(ReceiverService.NoteMaxLength, ErrorMessage = "Примітка не може бути довшою за {1} символів.")]
    [DataType(DataType.MultilineText)]
    public string? Note { get; set; }

    // Список для <select> заповнює контролер; з форми він не приходить і не перевіряється
    [BindNever]
    [ValidateNever]
    public SelectList Products { get; set; } = new(Array.Empty<ProductDto>());

    // Правило, що зачіпає кілька полів: велика партія повинна мати накладну
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Quantity > 1000 && string.IsNullOrWhiteSpace(InvoiceNumber))
        {
            yield return new ValidationResult("Для партії понад 1000 одиниць обов'язковий номер накладної.",
                [nameof(InvoiceNumber)]);
        }
    }

    public static ReceiptEditViewModel FromDto(ReceiptDto receipt) => new()
    {
        ProductId = receipt.ProductId,
        Quantity = receipt.Quantity,
        ReceivedAt = receipt.ReceivedAt,
        Supplier = receipt.Supplier,
        InvoiceNumber = receipt.InvoiceNumber,
        Note = receipt.Note
    };

    public ReceiptDto ToDto(int userId)
    {
        var dto = new ReceiptDto { UserId = userId };
        ApplyTo(dto);
        return dto;
    }

    // Переносить лише поля форми; Id і UserId залишаються такими, як у базі
    public void ApplyTo(ReceiptDto receipt)
    {
        receipt.ProductId = ProductId ?? 0;
        receipt.Quantity = Quantity ?? 0;
        receipt.ReceivedAt = ReceivedAt ?? default;
        receipt.Supplier = Supplier;
        receipt.InvoiceNumber = InvoiceNumber;
        receipt.Note = Note;
    }
}
