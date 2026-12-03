namespace ReceivingSystem.Mvc.Models;

public class ReceiptIndexViewModel
{
    public string? Search { get; set; }
    public List<ReceiptDisplayViewModel> Receipts { get; set; } = [];
    public int TotalQuantity => Receipts.Sum(r => r.Quantity);
}
