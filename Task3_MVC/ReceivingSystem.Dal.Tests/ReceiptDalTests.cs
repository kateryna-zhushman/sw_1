using ReceivingSystem.Dal.Models;
using ReceivingSystem.Dal.Sql;
using Xunit;

namespace ReceivingSystem.Dal.Tests;

public class ReceiptDalTests
{
    [Fact]
    public void AddUpdateDelete_WorksWithCopies()
    {
        var dal = new ReceiptDal("");
        var receipt = new Receipt { ProductId = 101, Quantity = 5, Supplier = "А" };

        var id = dal.Add(receipt);
        receipt.Quantity = 999; // зміна об'єкта після Add не потрапляє в сховище

        Assert.Equal(5, dal.GetById(id)!.Quantity);

        var loaded = dal.GetById(id)!;
        loaded.Quantity = 7;
        Assert.True(dal.Update(loaded));
        Assert.Equal(7, dal.GetById(id)!.Quantity);

        Assert.True(dal.Delete(id));
        Assert.Null(dal.GetById(id));
        Assert.False(dal.Update(loaded));
    }
}
