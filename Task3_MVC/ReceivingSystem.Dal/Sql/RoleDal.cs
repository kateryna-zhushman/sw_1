using ReceivingSystem.Dal.Interfaces;
using ReceivingSystem.Dal.Models;
namespace ReceivingSystem.Dal.Sql;

// Ролі системи: адміністратор, приймальник товару, переглядач (лише читання)
public class RoleDal : IRoleDal
{
    private static readonly List<Role> Items =
    [
        new Role { Id = 1, Name = "Admin" },
        new Role { Id = 2, Name = "Receiver" },
        new Role { Id = 3, Name = "Viewer" }
    ];

    public RoleDal(string conn) { }

    public Role? GetById(int id) => Items.FirstOrDefault(r => r.Id == id);

    public Role? GetByName(string name) =>
        Items.FirstOrDefault(r => r.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public IEnumerable<Role> GetAll() => Items.ToList();
}
