namespace ReceivingSystem.Bll.Dto;

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int CategoryId { get; set; }

    // Заповнює BL: назва категорії для групування в списку товарів
    public string CategoryName { get; set; } = string.Empty;
}
