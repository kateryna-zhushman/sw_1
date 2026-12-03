using Moq;
using ReceivingSystem.Bll.Exceptions;
using ReceivingSystem.Bll.Security;
using ReceivingSystem.Bll.Services;
using ReceivingSystem.Dal.Sql;
using Xunit;

namespace ReceivingSystem.Bll.Tests;

public class AuthServiceTests
{
    private readonly AuthService _service = new(new UserDal(""), new RoleDal(""), new PasswordHasher(), ReceiverServiceTests.CreateMapper());

    [Fact]
    public void ValidateCredentials_CorrectPassword_ReturnsUserWithRole()
    {
        _service.CreateUser("receiver", "receiver123", RoleNames.Receiver);

        var user = _service.ValidateCredentials(" receiver ", "receiver123");

        Assert.NotNull(user);
        Assert.Equal(RoleNames.Receiver, user!.RoleName);
        Assert.True(_service.IsReceiver(user));
    }

    [Theory]
    [InlineData("receiver", "wrong")]
    [InlineData("nobody", "receiver123")]
    public void ValidateCredentials_WrongLoginOrPassword_ReturnsNull(string login, string password)
    {
        _service.CreateUser("receiver", "receiver123", RoleNames.Receiver);

        Assert.Null(_service.ValidateCredentials(login, password));
    }

    [Fact]
    public void CreateUser_DuplicateShortPasswordUnknownRole_Throws()
    {
        _service.CreateUser("viewer", "viewer123", RoleNames.Viewer);

        var ex = Assert.Throws<BusinessRuleException>(() => _service.CreateUser("VIEWER", "123", "Boss"));

        Assert.Equal(3, ex.Errors.Count);
    }
}
