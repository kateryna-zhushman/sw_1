using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using Moq;
using ReceivingSystem.Bll.Dto;
using ReceivingSystem.Bll.Exceptions;
using ReceivingSystem.Bll.Services;
using ReceivingSystem.Mvc.Controllers;
using ReceivingSystem.Mvc.Models;
using ReceivingSystem.Mvc.Security;

namespace ReceivingSystem.Mvc.Tests;

[TestFixture]
public class ReceiptsControllerTests
{
    private Mock<IReceiverService> _service = null!;
    private Mock<IWebUserSession> _session = null!;
    private FakeLogger<ReceiptsController> _logger = null!;
    private FakeTimeProvider _time = null!;
    private ReceiptsController _controller = null!;

    private static ReceiptDto SampleReceipt(int id = 5, int userId = 2) => new()
    {
        Id = id,
        ProductId = 102,
        UserId = userId,
        Quantity = 40,
        ReceivedAt = new DateTime(2026, 12, 1, 9, 30, 0),
        Supplier = "ТОВ «Молочар»",
        InvoiceNumber = "ТН-17",
        ProductName = "Молоко 2.5%",
        CategoryName = "Продукти харчування",
        ReceivedBy = "receiver"
    };

    [SetUp]
    public void SetUp()
    {
        _service = new Mock<IReceiverService>();
        _service.Setup(s => s.GetProducts()).Returns(
        [
            new ProductDto { Id = 101, Name = "Хліб житній", CategoryId = 1, CategoryName = "Продукти харчування" },
            new ProductDto { Id = 201, Name = "Мило рідке", CategoryId = 2, CategoryName = "Побутова хімія" }
        ]);

        _session = new Mock<IWebUserSession>();
        _session.Setup(s => s.CurrentUser).Returns(new UserDto { Id = 2, Username = "receiver", RoleName = AppRoles.Receiver });

        _logger = new FakeLogger<ReceiptsController>();
        _time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 10, 15, 42, TimeSpan.Zero));
        _time.SetLocalTimeZone(TimeZoneInfo.Utc);

        _controller = new ReceiptsController(_service.Object, _session.Object, TestHelpers.CreateMapper(), _logger, _time);
        TestHelpers.Attach(_controller, TestHelpers.Principal(2, "receiver", AppRoles.Receiver));
    }

    [TearDown]
    public void TearDown() => _controller.Dispose();

    [Test]
    public void Index_ReturnsMappedReceiptsAndKeepsSearch()
    {
        _service.Setup(s => s.GetReceipts("молоко")).Returns([SampleReceipt()]);

        var result = _controller.Index("молоко");

        var model = (ReceiptIndexViewModel)((ViewResult)result).Model!;
        Assert.That(model.Search, Is.EqualTo("молоко"));
        Assert.That(model.Receipts, Has.Count.EqualTo(1));
        var row = model.Receipts[0];
        Assert.That(row.Product, Is.EqualTo("Молоко 2.5%"));
        Assert.That(row.Category, Is.EqualTo("Продукти харчування"));
        Assert.That(row.InvoiceNumber, Is.EqualTo("ТН-17"));
        Assert.That(model.TotalQuantity, Is.EqualTo(40));
    }

    [Test]
    public void Index_ReceiptWithoutInvoice_ShowsDash()
    {
        var receipt = SampleReceipt();
        receipt.InvoiceNumber = null;
        _service.Setup(s => s.GetReceipts(null)).Returns([receipt]);

        var model = (ReceiptIndexViewModel)((ViewResult)_controller.Index(null)).Model!;

        Assert.That(model.Receipts[0].InvoiceNumber, Is.EqualTo("—"));
    }

    [Test]
    public void Details_Missing_ReturnsNotFound()
    {
        _service.Setup(s => s.GetReceiptById(999)).Returns((ReceiptDto?)null);

        Assert.That(_controller.Details(999), Is.InstanceOf<NotFoundResult>());
    }

    [Test]
    public void Details_Existing_ReturnsDisplayModel()
    {
        _service.Setup(s => s.GetReceiptById(5)).Returns(SampleReceipt());

        var model = (ReceiptDisplayViewModel)((ViewResult)_controller.Details(5)).Model!;

        Assert.That(model.Id, Is.EqualTo(5));
        Assert.That(model.ReceivedBy, Is.EqualTo("receiver"));
    }

    [Test]
    public void Create_Get_PrefillsCurrentTimeAndGroupedProducts()
    {
        var model = (ReceiptEditViewModel)((ViewResult)_controller.Create()).Model!;

        Assert.That(model.ReceivedAt, Is.EqualTo(new DateTime(2026, 12, 3, 10, 15, 0)), "Секунди відкинуто");
        Assert.That(model.Products.Count(), Is.EqualTo(2));
        Assert.That(model.Products.First().Group?.Name, Is.EqualTo("Продукти харчування"));
    }

    [Test]
    public void Create_Valid_UsesUserFromCookieRedirectsAndLogs()
    {
        _service.Setup(s => s.CreateReceipt(It.IsAny<ReceiptDto>())).Returns(7);
        var model = new ReceiptEditViewModel
        {
            ProductId = 101, Quantity = 25, ReceivedAt = new DateTime(2026, 12, 3, 9, 0, 0),
            Supplier = "Хлібзавод №1", InvoiceNumber = "А-1"
        };

        var result = _controller.Create(model);

        Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo(nameof(ReceiptsController.Index)));
        Assert.That(_controller.TempData["StatusMessage"], Is.EqualTo("Документ приймання №7 збережено."));
        _service.Verify(s => s.CreateReceipt(It.Is<ReceiptDto>(r =>
            r.UserId == 2 && r.ProductId == 101 && r.Quantity == 25 && r.Supplier == "Хлібзавод №1")), Times.Once);

        var record = _logger.LatestRecord;
        Assert.That(record.Level, Is.EqualTo(LogLevel.Information));
        Assert.That(record.GetStructuredStateValue("ReceiptId"), Is.EqualTo("7"));
        Assert.That(record.GetStructuredStateValue("User"), Is.EqualTo("receiver"));
    }

    [Test]
    public void Create_InvalidModelState_ReturnsSameViewAndDoesNotCallService()
    {
        var model = new ReceiptEditViewModel { Quantity = 0 };
        // Валідацію робить MVC до виклику дії; у модульному тесті помилку додаємо вручну
        _controller.ModelState.AddModelError(nameof(ReceiptEditViewModel.Quantity), "Кількість має бути в межах 1–100000.");

        var view = (ViewResult)_controller.Create(model);

        Assert.That(view.Model, Is.SameAs(model));
        Assert.That(model.Products.Count(), Is.EqualTo(2), "Список товарів заповнюється знову");
        _service.Verify(s => s.CreateReceipt(It.IsAny<ReceiptDto>()), Times.Never);
    }

    [Test]
    public void Create_BusinessRuleViolation_ShowsErrorsInModelState()
    {
        _service.Setup(s => s.CreateReceipt(It.IsAny<ReceiptDto>()))
            .Throws(new BusinessRuleException("Накладна № А-1 уже зареєстрована."));
        var model = new ReceiptEditViewModel { ProductId = 101, Quantity = 1, ReceivedAt = DateTime.Today, Supplier = "Постачальник", InvoiceNumber = "А-1" };

        var view = (ViewResult)_controller.Create(model);

        Assert.That(view.Model, Is.SameAs(model));
        Assert.That(_controller.ModelState[string.Empty]!.Errors[0].ErrorMessage, Is.EqualTo("Накладна № А-1 уже зареєстрована."));
    }

    [Test]
    public void Edit_Get_Missing_ReturnsNotFound()
    {
        _service.Setup(s => s.GetReceiptById(42)).Returns((ReceiptDto?)null);

        Assert.That(_controller.Edit(42), Is.InstanceOf<NotFoundResult>());
    }

    [Test]
    public void Edit_Get_FillsFormFromDto()
    {
        _service.Setup(s => s.GetReceiptById(5)).Returns(SampleReceipt());

        var view = (ViewResult)_controller.Edit(5);
        var model = (ReceiptEditViewModel)view.Model!;

        Assert.That(model.ProductId, Is.EqualTo(102));
        Assert.That(model.Supplier, Is.EqualTo("ТОВ «Молочар»"));
        Assert.That(view.ViewData["ReceiptId"], Is.EqualTo(5));
    }

    [Test]
    public void Edit_Post_KeepsOriginalReceiverAndSavesFormFields()
    {
        // Документ прийняв користувач 9; редагує інший — автор не змінюється
        _service.Setup(s => s.GetReceiptById(5)).Returns(SampleReceipt(userId: 9));
        _service.Setup(s => s.UpdateReceipt(It.IsAny<ReceiptDto>())).Returns(true);
        var model = new ReceiptEditViewModel { ProductId = 103, Quantity = 12, ReceivedAt = new DateTime(2026, 12, 2), Supplier = "Сироварня" };

        var result = _controller.Edit(5, model);

        Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
        _service.Verify(s => s.UpdateReceipt(It.Is<ReceiptDto>(r =>
            r.Id == 5 && r.UserId == 9 && r.ProductId == 103 && r.Quantity == 12 && r.Supplier == "Сироварня")), Times.Once);
    }

    [Test]
    public void Edit_Post_Missing_ReturnsNotFound()
    {
        _service.Setup(s => s.GetReceiptById(5)).Returns((ReceiptDto?)null);

        Assert.That(_controller.Edit(5, new ReceiptEditViewModel()), Is.InstanceOf<NotFoundResult>());
        _service.Verify(s => s.UpdateReceipt(It.IsAny<ReceiptDto>()), Times.Never);
    }

    [Test]
    public void DeleteConfirmed_Existing_RedirectsAndLogs()
    {
        _service.Setup(s => s.DeleteReceipt(5)).Returns(true);

        var result = _controller.DeleteConfirmed(5);

        Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo(nameof(ReceiptsController.Index)));
        Assert.That(_logger.LatestRecord.Message, Does.Contain("Receipt 5 deleted"));
    }

    [Test]
    public void DeleteConfirmed_Missing_ReturnsNotFound()
    {
        _service.Setup(s => s.DeleteReceipt(5)).Returns(false);

        Assert.That(_controller.DeleteConfirmed(5), Is.InstanceOf<NotFoundResult>());
    }

    // ---- Авторизація: атрибути задають, хто що може ----

    [Test]
    public void Controller_RequiresAuthenticatedUser()
    {
        Assert.That(typeof(ReceiptsController).GetCustomAttribute<AuthorizeAttribute>(), Is.Not.Null);
    }

    [TestCase(nameof(ReceiptsController.Create), AppRoles.ReceiverOrAdmin)]
    [TestCase(nameof(ReceiptsController.Edit), AppRoles.ReceiverOrAdmin)]
    [TestCase(nameof(ReceiptsController.Delete), AppRoles.Admin)]
    [TestCase(nameof(ReceiptsController.DeleteConfirmed), AppRoles.Admin)]
    public void ProtectedActions_RequireRoles(string action, string roles)
    {
        var methods = typeof(ReceiptsController).GetMethods().Where(m => m.Name == action).ToList();

        Assert.That(methods, Is.Not.Empty);
        foreach (var method in methods)
        {
            Assert.That(method.GetCustomAttribute<AuthorizeAttribute>()?.Roles, Is.EqualTo(roles), method.ToString());
        }
    }

    [TestCase(nameof(ReceiptsController.Index))]
    [TestCase(nameof(ReceiptsController.Details))]
    public void ReadActions_AvailableToAnyRole(string action)
    {
        var method = typeof(ReceiptsController).GetMethod(action)!;
        Assert.That(method.GetCustomAttribute<AuthorizeAttribute>(), Is.Null);
    }
}
