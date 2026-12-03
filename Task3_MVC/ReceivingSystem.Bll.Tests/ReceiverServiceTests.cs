using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;
using ReceivingSystem.Bll.Dto;
using ReceivingSystem.Bll.Exceptions;
using ReceivingSystem.Bll.Mapping;
using ReceivingSystem.Bll.Services;
using ReceivingSystem.Dal.Interfaces;
using ReceivingSystem.Dal.Models;
using Xunit;

namespace ReceivingSystem.Bll.Tests;

public class ReceiverServiceTests
{
    private readonly Mock<ICategoryDal> _categoryDal = new();
    private readonly Mock<IProductDal> _productDal = new();
    private readonly Mock<IReceiptDal> _receiptDal = new();
    private readonly Mock<IUserDal> _userDal = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero));
    private readonly ReceiverService _service;

    public static IMapper CreateMapper() =>
        new MapperConfiguration(cfg => cfg.AddProfile<EntityToDtoProfile>(), NullLoggerFactory.Instance).CreateMapper();

    public ReceiverServiceTests()
    {
        _time.SetLocalTimeZone(TimeZoneInfo.Utc);
        _categoryDal.Setup(d => d.GetAll()).Returns([new Category { Id = 1, Name = "Продукти харчування" }]);
        _productDal.Setup(d => d.GetAll()).Returns([new Product { Id = 101, Name = "Хліб житній", CategoryId = 1 }]);
        _productDal.Setup(d => d.GetById(101)).Returns(new Product { Id = 101, Name = "Хліб житній", CategoryId = 1 });
        _userDal.Setup(d => d.GetAll()).Returns([new User { Id = 2, Username = "receiver" }]);
        _receiptDal.Setup(d => d.GetAll(It.IsAny<string>())).Returns([]);

        _service = new ReceiverService(_categoryDal.Object, _productDal.Object, _receiptDal.Object, _userDal.Object, CreateMapper(), _time);
    }

    private static ReceiptDto Valid() => new()
    {
        ProductId = 101, UserId = 2, Quantity = 10, ReceivedAt = new DateTime(2026, 12, 3, 9, 0, 0), Supplier = " Хлібзавод ", InvoiceNumber = " ТН-1 "
    };

    [Fact]
    public void MapperConfiguration_IsValid()
    {
        new MapperConfiguration(cfg => cfg.AddProfile<EntityToDtoProfile>(), NullLoggerFactory.Instance).AssertConfigurationIsValid();
    }

    [Fact]
    public void AddReceipt_ZeroQuantity_ReturnsFalse()
    {
        bool result = _service.AddReceipt(101, 1, 0, out string error);

        Assert.False(result);
        Assert.Equal("Кількість повинна бути більшою за 0.", error);
    }

    [Fact]
    public void CreateReceipt_Valid_TrimsFieldsAndSaves()
    {
        _receiptDal.Setup(d => d.Add(It.IsAny<Receipt>())).Returns(7);

        var id = _service.CreateReceipt(Valid());

        Assert.Equal(7, id);
        _receiptDal.Verify(d => d.Add(It.Is<Receipt>(r => r.Supplier == "Хлібзавод" && r.InvoiceNumber == "ТН-1" && r.UserId == 2)), Times.Once);
    }

    [Fact]
    public void CreateReceipt_DuplicateInvoice_ThrowsAndDoesNotSave()
    {
        _receiptDal.Setup(d => d.GetAll(It.IsAny<string>())).Returns([new Receipt { Id = 1, InvoiceNumber = "тн-1" }]);

        var ex = Assert.Throws<BusinessRuleException>(() => _service.CreateReceipt(Valid()));

        Assert.Contains("Накладна № ТН-1 уже зареєстрована.", ex.Errors);
        _receiptDal.Verify(d => d.Add(It.IsAny<Receipt>()), Times.Never);
    }

    [Fact]
    public void CreateReceipt_SeveralViolations_ReportsAllErrors()
    {
        var dto = Valid();
        dto.ProductId = 999;
        dto.Supplier = "";
        dto.ReceivedAt = new DateTime(2026, 12, 5);

        var ex = Assert.Throws<BusinessRuleException>(() => _service.CreateReceipt(dto));

        Assert.Equal(3, ex.Errors.Count);
        Assert.Contains("Дата приймання не може бути в майбутньому.", ex.Errors);
    }

    [Fact]
    public void UpdateReceipt_SameInvoiceOnSameReceipt_IsNotDuplicate()
    {
        _receiptDal.Setup(d => d.GetById(1)).Returns(new Receipt { Id = 1 });
        _receiptDal.Setup(d => d.GetAll(It.IsAny<string>())).Returns([new Receipt { Id = 1, InvoiceNumber = "ТН-1" }]);
        _receiptDal.Setup(d => d.Update(It.IsAny<Receipt>())).Returns(true);
        var dto = Valid();
        dto.Id = 1;

        Assert.True(_service.UpdateReceipt(dto));
    }

    [Fact]
    public void GetReceipts_SearchByProductName_ReturnsEnrichedDtos()
    {
        _receiptDal.Setup(d => d.GetAll(It.IsAny<string>())).Returns(
        [
            new Receipt { Id = 1, ProductId = 101, UserId = 2, Quantity = 5, Supplier = "Хлібзавод" },
            new Receipt { Id = 2, ProductId = 555, UserId = 2, Quantity = 1, Supplier = "Інший" }
        ]);

        var result = _service.GetReceipts("хліб").ToList();

        var single = Assert.Single(result);
        Assert.Equal("Хліб житній", single.ProductName);
        Assert.Equal("Продукти харчування", single.CategoryName);
        Assert.Equal("receiver", single.ReceivedBy);
    }
}
