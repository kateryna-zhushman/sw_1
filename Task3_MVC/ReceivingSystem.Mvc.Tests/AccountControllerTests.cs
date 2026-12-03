using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Moq;
using ReceivingSystem.Bll.Dto;
using ReceivingSystem.Bll.Services;
using ReceivingSystem.Mvc.Controllers;
using ReceivingSystem.Mvc.Models;
using ReceivingSystem.Mvc.Security;

namespace ReceivingSystem.Mvc.Tests;

[TestFixture]
public class AccountControllerTests
{
    private Mock<IAuthService> _auth = null!;
    private Mock<IWebUserSession> _session = null!;
    private FakeLogger<AccountController> _logger = null!;
    private AccountController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _auth = new Mock<IAuthService>();
        _session = new Mock<IWebUserSession>();
        _logger = new FakeLogger<AccountController>();

        _controller = new AccountController(_auth.Object, _session.Object, _logger);
        TestHelpers.Attach(_controller);

        // Url.IsLocalUrl у тесті відповідає мок: «наші» адреси починаються з /
        var url = new Mock<IUrlHelper>();
        url.Setup(u => u.IsLocalUrl(It.IsAny<string?>())).Returns((string? u) => u != null && u.StartsWith('/') && !u.StartsWith("//"));
        _controller.Url = url.Object;
    }

    [TearDown]
    public void TearDown() => _controller.Dispose();

    [Test]
    public async Task Login_WrongPassword_ShowsGenericErrorLogsWarningAndDoesNotSignIn()
    {
        _auth.Setup(s => s.ValidateCredentials("receiver", "wrong-pass")).Returns((UserDto?)null);
        var model = new LoginViewModel { Username = "receiver", Password = "wrong-pass" };

        var result = await _controller.Login(model);

        Assert.That(((ViewResult)result).Model, Is.SameAs(model));
        Assert.That(_controller.ModelState[string.Empty]!.Errors[0].ErrorMessage, Is.EqualTo("Неправильний логін або пароль."));
        _session.Verify(s => s.SignInAsync(It.IsAny<UserDto>(), It.IsAny<bool>()), Times.Never);

        Assert.That(_logger.LatestRecord.Level, Is.EqualTo(LogLevel.Warning));
        Assert.That(_logger.LatestRecord.Message, Does.Contain("receiver"));
        Assert.That(_logger.LatestRecord.Message, Does.Not.Contain("wrong-pass"), "Пароль не потрапляє в журнал");
    }

    [Test]
    public async Task Login_Valid_SignsInAndRedirectsToLocalReturnUrl()
    {
        var user = new UserDto { Id = 2, Username = "receiver", RoleName = AppRoles.Receiver };
        _auth.Setup(s => s.ValidateCredentials("receiver", "receiver123")).Returns(user);

        var result = await _controller.Login(new LoginViewModel
        {
            Username = "receiver", Password = "receiver123", RememberMe = true, ReturnUrl = "/Receipts/Create"
        });

        Assert.That(((RedirectResult)result).Url, Is.EqualTo("/Receipts/Create"));
        _session.Verify(s => s.SignInAsync(user, true), Times.Once);
        Assert.That(_controller.TempData["StatusMessage"], Is.EqualTo("Вітаємо, receiver!"));
        Assert.That(_logger.LatestRecord.GetStructuredStateValue("Role"), Is.EqualTo(AppRoles.Receiver));
    }

    // Захист від відкритого перенаправлення: чужа адреса або її відсутність — на головну
    [TestCase("https://evil.example/")]
    [TestCase("//evil.example")]
    [TestCase(null)]
    public async Task Login_NonLocalReturnUrl_RedirectsHome(string? returnUrl)
    {
        _auth.Setup(s => s.ValidateCredentials(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(new UserDto { Id = 1, Username = "admin", RoleName = AppRoles.Admin });

        var result = await _controller.Login(new LoginViewModel { Username = "admin", Password = "admin123", ReturnUrl = returnUrl });

        var redirect = (RedirectToActionResult)result;
        Assert.That(redirect.ControllerName, Is.EqualTo("Home"));
        Assert.That(redirect.ActionName, Is.EqualTo(nameof(HomeController.Index)));
    }

    [Test]
    public async Task Login_InvalidModelState_DoesNotCheckCredentials()
    {
        _controller.ModelState.AddModelError(nameof(LoginViewModel.Password), "Введіть пароль.");

        var result = await _controller.Login(new LoginViewModel { Username = "receiver" });

        Assert.That(result, Is.InstanceOf<ViewResult>());
        _auth.Verify(s => s.ValidateCredentials(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task Logout_SignsOutAndRedirectsHome()
    {
        var result = await _controller.Logout();

        _session.Verify(s => s.SignOutAsync(), Times.Once);
        Assert.That(((RedirectToActionResult)result).ControllerName, Is.EqualTo("Home"));
        Assert.That(_controller.TempData["StatusMessage"], Is.EqualTo("Ви вийшли із системи."));
    }

    [Test]
    public void AccessDenied_ShowsCurrentUserRoleAndRequestedPage()
    {
        _session.Setup(s => s.CurrentUser).Returns(new UserDto { Id = 3, Username = "viewer", RoleName = AppRoles.Viewer });

        var model = (AccessDeniedViewModel)((ViewResult)_controller.AccessDenied("/Receipts/Create")).Model!;

        Assert.That(model.Username, Is.EqualTo("viewer"));
        Assert.That(model.Role, Is.EqualTo(AppRoles.Viewer));
        Assert.That(model.ReturnUrl, Is.EqualTo("/Receipts/Create"));
    }
}
