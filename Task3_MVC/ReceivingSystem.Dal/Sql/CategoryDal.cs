using ReceivingSystem.Dal.Interfaces;
using ReceivingSystem.Dal.Models;
namespace ReceivingSystem.Dal.Sql;

// Імітація таблиці категорій у пам'яті (рядок підключення приймається для сумісності)
public class CategoryDal : ICategoryDal
{
    private static readonly List<Category> Items =
    [
        new Category { Id = 1, Name = "Продукти харчування" },
        new Category { Id = 2, Name = "Побутова хімія" },
        new Category { Id = 3, Name = "Канцтовари" }
    ];

    public CategoryDal(string connectionString) { }

    public IEnumerable<Category> GetAll() => Items.ToList();

    public Category? GetById(int id) => Items.FirstOrDefault(c => c.Id == id);
}
