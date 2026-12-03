using ReceivingSystem.Dal.Interfaces;
using ReceivingSystem.Dal.Models;
namespace ReceivingSystem.Dal.Sql;

// Документи приймання в пам'яті. Назовні віддаються копії, щоб зміни об'єкта не потрапляли в «базу» без Update
public class ReceiptDal : IReceiptDal
{
    private readonly List<Receipt> _items = new();
    private readonly object _sync = new();

    public ReceiptDal(string connectionString) { }

    public int Add(Receipt receipt)
    {
        lock (_sync)
        {
            receipt.Id = _items.Count == 0 ? 1 : _items.Max(r => r.Id) + 1;
            _items.Add(Copy(receipt));
            return receipt.Id;
        }
    }

    public IEnumerable<Receipt> GetAll(string filter = "")
    {
        lock (_sync)
        {
            IEnumerable<Receipt> query = _items;
            if (!string.IsNullOrWhiteSpace(filter))
            {
                var f = filter.Trim();
                query = query.Where(r =>
                    r.ProductId.ToString().Contains(f) ||
                    r.UserId.ToString().Contains(f) ||
                    r.Supplier.Contains(f, StringComparison.OrdinalIgnoreCase) ||
                    (r.InvoiceNumber ?? string.Empty).Contains(f, StringComparison.OrdinalIgnoreCase));
            }

            return query.OrderByDescending(r => r.ReceivedAt).Select(Copy).ToList();
        }
    }

    public Receipt? GetById(int id)
    {
        lock (_sync)
        {
            var item = _items.FirstOrDefault(r => r.Id == id);
            return item is null ? null : Copy(item);
        }
    }

    public bool Update(Receipt receipt)
    {
        lock (_sync)
        {
            var index = _items.FindIndex(r => r.Id == receipt.Id);
            if (index < 0)
            {
                return false;
            }

            _items[index] = Copy(receipt);
            return true;
        }
    }

    public bool Delete(int id)
    {
        lock (_sync)
        {
            return _items.RemoveAll(r => r.Id == id) > 0;
        }
    }

    private static Receipt Copy(Receipt r) => new()
    {
        Id = r.Id,
        ProductId = r.ProductId,
        UserId = r.UserId,
        Quantity = r.Quantity,
        ReceivedAt = r.ReceivedAt,
        Supplier = r.Supplier,
        InvoiceNumber = r.InvoiceNumber,
        Note = r.Note
    };
}
