using ReceivingSystem.Dal.Models;
namespace ReceivingSystem.Dal.Interfaces;

public interface IAccessDeniedLogDal
{
    int Add(AccessDeniedEntry entry);
    IEnumerable<AccessDeniedEntry> GetLatest(int count);
}
