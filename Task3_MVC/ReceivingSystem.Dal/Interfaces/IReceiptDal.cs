using ReceivingSystem.Dal.Models;
namespace ReceivingSystem.Dal.Interfaces;

public interface IReceiptDal
{
    int Add(Receipt receipt);
    IEnumerable<Receipt> GetAll(string searchFilter = "");
    Receipt? GetById(int id);
    bool Update(Receipt receipt);
    bool Delete(int id);
}
