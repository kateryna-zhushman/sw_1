using AutoMapper;
using ReceivingSystem.Bll.Dto;
using ReceivingSystem.Bll.Exceptions;
using ReceivingSystem.Dal.Interfaces;
using ReceivingSystem.Dal.Models;

namespace ReceivingSystem.Bll.Services;

public class ReceiverService : IReceiverService
{
    // Обмеження бізнес-правил. Ті самі константи використовують атрибути валідації у вебзастосунку
    public const int QuantityMin = 1;
    public const int QuantityMax = 100_000;
    public const int SupplierMaxLength = 100;
    public const int InvoiceNumberMaxLength = 30;
    public const int NoteMaxLength = 500;

    private readonly ICategoryDal _categoryDal;
    private readonly IProductDal _productDal;
    private readonly IReceiptDal _receiptDal;
    private readonly IUserDal _userDal;
    private readonly IMapper _mapper;
    private readonly TimeProvider _timeProvider;

    public ReceiverService(ICategoryDal categoryDal, IProductDal productDal, IReceiptDal receiptDal,
        IUserDal userDal, IMapper mapper, TimeProvider? timeProvider = null)
    {
        _categoryDal = categoryDal;
        _productDal = productDal;
        _receiptDal = receiptDal;
        _userDal = userDal;
        _mapper = mapper;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public IEnumerable<CategoryDto> GetCategories() =>
        _mapper.Map<List<CategoryDto>>(_categoryDal.GetAll());

    public IEnumerable<ProductDto> GetProductsByCategoryId(int categoryId) =>
        WithCategoryNames(_productDal.GetByCategoryId(categoryId));

    public IEnumerable<ProductDto> GetProducts() =>
        WithCategoryNames(_productDal.GetAll());

    public IEnumerable<ReceiptDto> GetReceipts(string? searchFilter = "")
    {
        var receipts = Enrich(_receiptDal.GetAll());
        if (string.IsNullOrWhiteSpace(searchFilter))
        {
            return receipts;
        }

        // Пошук за товаром, категорією, постачальником, накладною або тим, хто прийняв
        var f = searchFilter.Trim();
        return receipts.Where(r =>
                r.ProductName.Contains(f, StringComparison.OrdinalIgnoreCase) ||
                r.CategoryName.Contains(f, StringComparison.OrdinalIgnoreCase) ||
                r.Supplier.Contains(f, StringComparison.OrdinalIgnoreCase) ||
                (r.InvoiceNumber ?? string.Empty).Contains(f, StringComparison.OrdinalIgnoreCase) ||
                r.ReceivedBy.Contains(f, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public ReceiptDto? GetReceiptById(int id)
    {
        var receipt = _receiptDal.GetById(id);
        return receipt is null ? null : Enrich(new[] { receipt }).Single();
    }

    public int CreateReceipt(ReceiptDto receipt)
    {
        Normalize(receipt);
        Validate(receipt, existingId: null);
        return _receiptDal.Add(_mapper.Map<Receipt>(receipt));
    }

    public bool UpdateReceipt(ReceiptDto receipt)
    {
        if (_receiptDal.GetById(receipt.Id) is null)
        {
            return false;
        }

        Normalize(receipt);
        Validate(receipt, existingId: receipt.Id);
        return _receiptDal.Update(_mapper.Map<Receipt>(receipt));
    }

    public bool DeleteReceipt(int id) => _receiptDal.Delete(id);

    public bool AddReceipt(int productId, int userId, int quantity, out string errorMessage)
    {
        try
        {
            CreateReceipt(new ReceiptDto
            {
                ProductId = productId,
                UserId = userId,
                Quantity = quantity,
                ReceivedAt = _timeProvider.GetLocalNow().DateTime,
                Supplier = "Не вказано"
            });
            errorMessage = string.Empty;
            return true;
        }
        catch (BusinessRuleException ex)
        {
            errorMessage = ex.Errors[0];
            return false;
        }
    }

    // Прибирає зайві пробіли; порожні необов'язкові поля стають null
    private static void Normalize(ReceiptDto receipt)
    {
        receipt.Supplier = receipt.Supplier?.Trim() ?? string.Empty;
        receipt.InvoiceNumber = string.IsNullOrWhiteSpace(receipt.InvoiceNumber) ? null : receipt.InvoiceNumber.Trim();
        receipt.Note = string.IsNullOrWhiteSpace(receipt.Note) ? null : receipt.Note.Trim();
    }

    // Правила BL. Перевіряються незалежно від того, що вже перевірила форма: BL не довіряє клієнту
    private void Validate(ReceiptDto receipt, int? existingId)
    {
        var errors = new List<string>();

        if (receipt.Quantity < QuantityMin)
        {
            errors.Add("Кількість повинна бути більшою за 0.");
        }
        else if (receipt.Quantity > QuantityMax)
        {
            errors.Add($"Кількість не може перевищувати {QuantityMax}.");
        }

        if (receipt.ProductId <= 0)
        {
            errors.Add("Необхідно обрати товар.");
        }
        else if (_productDal.GetById(receipt.ProductId) is null)
        {
            errors.Add("Обраний товар не знайдено.");
        }

        if (string.IsNullOrEmpty(receipt.Supplier))
        {
            errors.Add("Вкажіть постачальника.");
        }
        else if (receipt.Supplier.Length > SupplierMaxLength)
        {
            errors.Add($"Назва постачальника не може бути довшою за {SupplierMaxLength} символів.");
        }

        if (receipt.InvoiceNumber?.Length > InvoiceNumberMaxLength)
        {
            errors.Add($"Номер накладної не може бути довшим за {InvoiceNumberMaxLength} символів.");
        }
        else if (receipt.InvoiceNumber != null && _receiptDal.GetAll().Any(r =>
                     r.Id != existingId &&
                     string.Equals(r.InvoiceNumber, receipt.InvoiceNumber, StringComparison.OrdinalIgnoreCase)))
        {
            errors.Add($"Накладна № {receipt.InvoiceNumber} уже зареєстрована.");
        }

        if (receipt.Note?.Length > NoteMaxLength)
        {
            errors.Add($"Примітка не може бути довшою за {NoteMaxLength} символів.");
        }

        // Невеликий запас на різницю годинників клієнта й сервера
        if (receipt.ReceivedAt > _timeProvider.GetLocalNow().DateTime.AddMinutes(5))
        {
            errors.Add("Дата приймання не може бути в майбутньому.");
        }

        if (errors.Count > 0)
        {
            throw new BusinessRuleException(errors);
        }
    }

    private List<ProductDto> WithCategoryNames(IEnumerable<Product> products)
    {
        var categories = _categoryDal.GetAll().ToDictionary(c => c.Id, c => c.Name);
        var result = _mapper.Map<List<ProductDto>>(products);
        foreach (var p in result)
        {
            p.CategoryName = categories.GetValueOrDefault(p.CategoryId, "—");
        }

        return result;
    }

    // Дописує назви товару, категорії й користувача, яких немає в таблиці документів
    private List<ReceiptDto> Enrich(IEnumerable<Receipt> receipts)
    {
        var products = _productDal.GetAll().ToDictionary(p => p.Id);
        var categories = _categoryDal.GetAll().ToDictionary(c => c.Id, c => c.Name);
        var users = _userDal.GetAll().ToDictionary(u => u.Id, u => u.Username);

        var result = _mapper.Map<List<ReceiptDto>>(receipts);
        foreach (var r in result)
        {
            if (products.TryGetValue(r.ProductId, out var product))
            {
                r.ProductName = product.Name;
                r.CategoryName = categories.GetValueOrDefault(product.CategoryId, "—");
            }
            else
            {
                r.ProductName = $"Товар #{r.ProductId}";
                r.CategoryName = "—";
            }

            r.ReceivedBy = users.GetValueOrDefault(r.UserId, $"користувач #{r.UserId}");
        }

        return result;
    }
}
