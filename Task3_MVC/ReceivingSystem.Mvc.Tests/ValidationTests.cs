using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ReceivingSystem.Mvc.Models;

namespace ReceivingSystem.Mvc.Tests;

/// <summary>
/// Атрибути DataAnnotations моделі форми, власний атрибут [NotInFuture] і IValidatableObject.
/// </summary>
[TestFixture]
public class ValidationTests
{
    private IServiceProvider _services = null!;

    [SetUp]
    public void SetUp()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero));
        time.SetLocalTimeZone(TimeZoneInfo.Utc);
        _services = new ServiceCollection().AddSingleton<TimeProvider>(time).BuildServiceProvider();
    }

    private List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model, _services, null), results, validateAllProperties: true);
        return results;
    }

    private static ReceiptEditViewModel ValidModel() => new()
    {
        ProductId = 101, Quantity = 10, ReceivedAt = new DateTime(2026, 12, 3, 11, 0, 0), Supplier = "Хлібзавод", InvoiceNumber = "ТН-2026/1"
    };

    [Test]
    public void ValidModel_HasNoErrors()
    {
        Assert.That(Validate(ValidModel()), Is.Empty);
    }

    [Test]
    public void EmptyForm_ReportsRequiredFields()
    {
        var fields = Validate(new ReceiptEditViewModel()).SelectMany(r => r.MemberNames).ToList();

        Assert.That(fields, Is.SupersetOf(new[] { "ProductId", "Quantity", "ReceivedAt", "Supplier" }));
    }

    [TestCase(0, false)]
    [TestCase(1, true)]
    [TestCase(100_000, true)]
    [TestCase(100_001, false)]
    public void Quantity_Range(int quantity, bool valid)
    {
        var model = ValidModel();
        model.Quantity = quantity;

        Assert.That(Validate(model).Any(r => r.MemberNames.Contains("Quantity")), Is.EqualTo(!valid));
    }

    [Test]
    public void ReceivedAt_InFuture_IsRejectedByCustomAttribute()
    {
        var model = ValidModel();
        model.ReceivedAt = new DateTime(2026, 12, 4, 8, 0, 0);

        var error = Validate(model).Single(r => r.MemberNames.Contains("ReceivedAt"));
        Assert.That(error.ErrorMessage, Is.EqualTo("Поле «Дата приймання» не може містити дату в майбутньому."));
    }

    [TestCase("ТН-17", true)]
    [TestCase("A/2026-5", true)]
    [TestCase("ТН 17", false)]
    [TestCase("<script>", false)]
    public void InvoiceNumber_Format(string invoice, bool valid)
    {
        var model = ValidModel();
        model.InvoiceNumber = invoice;

        Assert.That(Validate(model).Any(r => r.MemberNames.Contains("InvoiceNumber")), Is.EqualTo(!valid));
    }

    [Test]
    public void LargeBatchWithoutInvoice_IsRejectedByValidatableObject()
    {
        var model = ValidModel();
        model.Quantity = 5000;
        model.InvoiceNumber = null;

        var error = Validate(model).Single();
        Assert.That(error.MemberNames, Does.Contain("InvoiceNumber"));
    }

    [Test]
    public void Login_RequiresUsernameAndPassword()
    {
        var fields = Validate(new LoginViewModel()).SelectMany(r => r.MemberNames).ToList();

        Assert.That(fields, Is.EquivalentTo(new[] { "Username", "Password" }));
    }
}
