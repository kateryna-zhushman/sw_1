namespace ReceivingSystem.Dal.Models;

public class Receipt
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int UserId { get; set; }
    public int Quantity { get; set; }
    public DateTime ReceivedAt { get; set; }

    // Постачальник і номер накладної — дані документа приймання
    public string Supplier { get; set; } = string.Empty;
    public string? InvoiceNumber { get; set; }
    public string? Note { get; set; }
}
