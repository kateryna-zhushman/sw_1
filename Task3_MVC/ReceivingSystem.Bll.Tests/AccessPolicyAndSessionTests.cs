using ReceivingSystem.Bll.Dto;
using ReceivingSystem.Bll.Security;
using ReceivingSystem.Bll.Services;
using ReceivingSystem.Dal.Sql;
using Xunit;

namespace ReceivingSystem.Bll.Tests;

public class AccessPolicyTests
{
    private readonly AccessPolicy _policy = new();

    private static UserDto User(string role) => new() { Id = 1, Username = "u", RoleName = role };

    [Theory]
    [InlineData(RoleNames.Admin, true, true, true)]
    [InlineData(RoleNames.Receiver, true, true, false)]
    [InlineData(RoleNames.Viewer, true, false, false)]
    [InlineData("Guest", false, false, false)]
    [InlineData("", false, false, false)]
    public void Permissions_DependOnRole(string role, bool view, bool receive, bool delete)
    {
        var user = User(role);

        Assert.Equal(view, _policy.CanView(user));
        Assert.Equal(receive, _policy.CanReceive(user));
        Assert.Equal(delete, _policy.CanDelete(user));
    }

    [Fact]
    public void Permissions_NoUser_DenyEverything()
    {
        Assert.False(_policy.CanView(null));
        Assert.False(_policy.CanReceive(null));
        Assert.False(_policy.CanDelete(null));
    }

    [Fact]
    public void RoleName_IsCaseInsensitive()
    {
        Assert.True(_policy.CanReceive(User("receiver")));
    }
}

public class UserSessionTests
{
    [Fact]
    public void SignInAndSignOut_ChangeCurrentUserAndRaiseEvent()
    {
        var session = new UserSession();
        var raised = 0;
        session.Changed += (_, _) => raised++;

        session.SignIn(new UserDto { Id = 2, Username = "receiver" });
        Assert.True(session.IsAuthenticated);
        Assert.Equal("receiver", session.CurrentUser!.Username);

        session.SignOut();
        Assert.False(session.IsAuthenticated);
        Assert.Null(session.CurrentUser);
        Assert.Equal(2, raised);
    }

    [Fact]
    public void SignIn_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new UserSession().SignIn(null!));
    }
}

public class DemoUsersTests
{
    [Fact]
    public void Seed_CreatesThreeUsersOnce()
    {
        var auth = new AuthService(new UserDal(""), new RoleDal(""), new PasswordHasher(), ReceiverServiceTests.CreateMapper());

        DemoUsers.Seed(auth);
        DemoUsers.Seed(auth); // повторний виклик не створює дублікатів

        var users = auth.GetUsers().ToList();
        Assert.Equal(3, users.Count);
        Assert.Equal(RoleNames.Viewer, auth.ValidateCredentials("viewer", "viewer123")!.RoleName);
    }
}
