using ReceivingSystem.Dal.Interfaces;
using ReceivingSystem.Dal.Models;
namespace ReceivingSystem.Dal.Sql;

// Користувачі в пам'яті. Екземпляр реєструється як Singleton, тому lock захищає список від паралельних запитів
public class UserDal : IUserDal
{
    private readonly List<User> _items = new();
    private readonly object _sync = new();

    public UserDal(string conn) { }

    public User? GetByUsername(string username)
    {
        lock (_sync)
        {
            return _items.FirstOrDefault(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        }
    }

    public User? GetById(int id)
    {
        lock (_sync)
        {
            return _items.FirstOrDefault(u => u.Id == id);
        }
    }

    public IEnumerable<User> GetAll()
    {
        lock (_sync)
        {
            return _items.ToList();
        }
    }

    public int Add(User user)
    {
        lock (_sync)
        {
            user.Id = _items.Count == 0 ? 1 : _items.Max(u => u.Id) + 1;
            _items.Add(user);
            return user.Id;
        }
    }
}
