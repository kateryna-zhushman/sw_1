namespace ReceivingSystem.Bll.Dto;

/// <summary>
/// Документ приймання товару. Поля ProductName, CategoryName і ReceivedBy заповнює BL для показу.
/// </summary>
public class ReceiptDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int UserId { get; set; }
    public int Quantity { get; set; }
    public DateTime ReceivedAt { get; set; }
    public string Supplier { get; set; } = string.Empty;
    public string? InvoiceNumber { get; set; }
    public string? Note { get; set; }

    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string ReceivedBy { get; set; } = string.Empty;
}
