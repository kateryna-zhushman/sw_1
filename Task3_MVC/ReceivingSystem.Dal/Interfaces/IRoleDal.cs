using ReceivingSystem.Dal.Models;
namespace ReceivingSystem.Dal.Interfaces;

public interface IRoleDal
{
    Role? GetById(int id);
    Role? GetByName(string name);
    IEnumerable<Role> GetAll();
}
