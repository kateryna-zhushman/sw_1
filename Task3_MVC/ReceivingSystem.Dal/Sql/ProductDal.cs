using ReceivingSystem.Dal.Interfaces;
using ReceivingSystem.Dal.Models;
namespace ReceivingSystem.Dal.Sql;

// Імітація таблиці товарів у пам'яті
public class ProductDal : IProductDal
{
    private static readonly List<Product> Items =
    [
        new Product { Id = 101, Name = "Хліб житній", CategoryId = 1 },
        new Product { Id = 102, Name = "Молоко 2.5%", CategoryId = 1 },
        new Product { Id = 103, Name = "Сир твердий", CategoryId = 1 },
        new Product { Id = 201, Name = "Мило рідке", CategoryId = 2 },
        new Product { Id = 202, Name = "Пральний порошок", CategoryId = 2 },
        new Product { Id = 301, Name = "Зошит 48 арк.", CategoryId = 3 },
        new Product { Id = 302, Name = "Ручка кулькова", CategoryId = 3 }
    ];

    public ProductDal(string connectionString) { }

    public IEnumerable<Product> GetAll() => Items.ToList();

    public IEnumerable<Product> GetByCategoryId(int categoryId) => Items.Where(p => p.CategoryId == categoryId).ToList();

    public Product? GetById(int id) => Items.FirstOrDefault(p => p.Id == id);
}
