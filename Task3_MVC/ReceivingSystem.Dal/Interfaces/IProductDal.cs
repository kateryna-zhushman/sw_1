using ReceivingSystem.Dal.Models;
namespace ReceivingSystem.Dal.Interfaces;

public interface IProductDal
{
    IEnumerable<Product> GetAll();
    IEnumerable<Product> GetByCategoryId(int categoryId);
    Product? GetById(int id);
}
