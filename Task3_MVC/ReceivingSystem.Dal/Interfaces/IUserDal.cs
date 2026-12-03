using ReceivingSystem.Dal.Models;
namespace ReceivingSystem.Dal.Interfaces;

public interface IUserDal
{
    User? GetByUsername(string username);
    User? GetById(int id);
    IEnumerable<User> GetAll();
    int Add(User user);
}
