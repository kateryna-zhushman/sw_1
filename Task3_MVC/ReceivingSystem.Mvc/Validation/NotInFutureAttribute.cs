using System.ComponentModel.DataAnnotations;

namespace ReceivingSystem.Mvc.Validation;

/// <summary>
/// Власний атрибут валідації: дата не може бути пізнішою за поточний момент.
/// «Зараз» береться з TimeProvider у DI (у тестах — підроблений годинник).
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class NotInFutureAttribute : ValidationAttribute
{
    public NotInFutureAttribute() : base("Поле «{0}» не може містити дату в майбутньому.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not DateTime date)
        {
            return ValidationResult.Success; // порожнє значення перевіряє [Required]
        }

        var timeProvider = (TimeProvider?)validationContext.GetService(typeof(TimeProvider)) ?? TimeProvider.System;
        var now = timeProvider.GetLocalNow().DateTime;

        return date <= now.AddMinutes(5)
            ? ValidationResult.Success
            : new ValidationResult(FormatErrorMessage(validationContext.DisplayName), [validationContext.MemberName!]);
    }
}
