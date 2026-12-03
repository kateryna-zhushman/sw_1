using ReceivingSystem.Dal.Interfaces;
using ReceivingSystem.Dal.Models;
namespace ReceivingSystem.Dal.Sql;

// Журнал відмов у доступі в пам'яті (у реальній системі — окрема таблиця)
public class AccessDeniedLogDal : IAccessDeniedLogDal
{
    private readonly List<AccessDeniedEntry> _items = new();
    private readonly object _sync = new();

    public AccessDeniedLogDal(string connectionString) { }

    public int Add(AccessDeniedEntry entry)
    {
        lock (_sync)
        {
            entry.Id = _items.Count + 1;
            _items.Add(entry);
            return entry.Id;
        }
    }

    public IEnumerable<AccessDeniedEntry> GetLatest(int count)
    {
        lock (_sync)
        {
            return _items.OrderByDescending(e => e.Id).Take(count).ToList();
        }
    }
}
