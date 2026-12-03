using ReceivingSystem.Bll.Dto;

namespace ReceivingSystem.Bll.Services;

/// <summary>
/// Бізнес-логіка ролі «Приймальник товару»: довідники, реєстрація, зміна й пошук документів приймання.
/// </summary>
public interface IReceiverService
{
    IEnumerable<CategoryDto> GetCategories();
    IEnumerable<ProductDto> GetProductsByCategoryId(int categoryId);
    IEnumerable<ProductDto> GetProducts();

    IEnumerable<ReceiptDto> GetReceipts(string? searchFilter = "");
    ReceiptDto? GetReceiptById(int id);

    /// <summary>Створює документ приймання. Порушені правила — <see cref="Exceptions.BusinessRuleException"/>.</summary>
    int CreateReceipt(ReceiptDto receipt);

    /// <summary>Зберігає зміни. false — документ не знайдено.</summary>
    bool UpdateReceipt(ReceiptDto receipt);

    bool DeleteReceipt(int id);

    /// <summary>Спрощений метод для застосунку WPF (без постачальника й накладної).</summary>
    bool AddReceipt(int productId, int userId, int quantity, out string errorMessage);
}
