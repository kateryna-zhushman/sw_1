using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Moq;
using ReceivingSystem.Bll.Dto;
using ReceivingSystem.Bll.Services;
using ReceivingSystem.Mvc.Security;

namespace ReceivingSystem.Mvc.Tests;

[TestFixture]
public class LoggingAuthorizationResultHandlerTests
{
    private FakeLogger<LoggingAuthorizationResultHandler> _logger = null!;
    private Mock<IAccessAuditService> _audit = null!;
    private Mock<IAuthenticationService> _authentication = null!;
    private LoggingAuthorizationResultHandler _handler = null!;
    private DefaultHttpContext _context = null!;
    private bool _nextCalled;

    private static readonly AuthorizationPolicy ReceiverPolicy =
        new AuthorizationPolicyBuilder().RequireRole(AppRoles.Receiver, AppRoles.Admin).Build();

    [SetUp]
    public void SetUp()
    {
        _logger = new FakeLogger<LoggingAuthorizationResultHandler>();
        _audit = new Mock<IAccessAuditService>();

        // Стандартний обробник викликає ForbidAsync/ChallengeAsync сервісу автентифікації — підміняємо його
        _authentication = new Mock<IAuthenticationService>();
        _authentication.Setup(a => a.ForbidAsync(It.IsAny<HttpContext>(), It.IsAny<string?>(), It.IsAny<AuthenticationProperties?>()))
            .Callback((HttpContext c, string? _, AuthenticationProperties? _) => c.Response.StatusCode = 403)
            .Returns(Task.CompletedTask);
        _authentication.Setup(a => a.ChallengeAsync(It.IsAny<HttpContext>(), It.IsAny<string?>(), It.IsAny<AuthenticationProperties?>()))
            .Callback((HttpContext c, string? _, AuthenticationProperties? _) => c.Response.StatusCode = 401)
            .Returns(Task.CompletedTask);

        var services = new ServiceCollection()
            .AddSingleton(_audit.Object)
            .AddSingleton(_authentication.Object)
            .BuildServiceProvider();

        _context = new DefaultHttpContext { RequestServices = services };
        _context.Request.Method = "GET";
        _context.Request.Path = "/Receipts/Create";
        _nextCalled = false;

        _handler = new LoggingAuthorizationResultHandler(_logger, new AuthorizationMiddlewareResultHandler());
    }

    private Task Next(HttpContext _)
    {
        _nextCalled = true;
        return Task.CompletedTask;
    }

    [Test]
    public async Task Forbidden_LogsWarningRecordsAuditAndReturns403()
    {
        _context.User = TestHelpers.Principal(3, "viewer", AppRoles.Viewer);

        await _handler.HandleAsync(Next, _context, ReceiverPolicy, PolicyAuthorizationResult.Forbid());

        var record = _logger.LatestRecord;
        Assert.That(record.Level, Is.EqualTo(LogLevel.Warning));
        Assert.That(record.GetStructuredStateValue("User"), Is.EqualTo("viewer"));
        Assert.That(record.GetStructuredStateValue("Roles"), Is.EqualTo(AppRoles.Viewer));
        Assert.That(record.GetStructuredStateValue("Path"), Is.EqualTo("/Receipts/Create"));
        Assert.That(record.GetStructuredStateValue("RequiredRoles"), Is.EqualTo("Receiver,Admin"));

        _audit.Verify(a => a.RecordAccessDenied(It.Is<AccessDeniedEntryDto>(e =>
            e.Username == "viewer" && e.Roles == AppRoles.Viewer && e.Method == "GET" && e.Path == "/Receipts/Create")), Times.Once);

        Assert.That(_context.Response.StatusCode, Is.EqualTo(403));
        Assert.That(_nextCalled, Is.False, "Дія контролера не виконується");
    }

    [Test]
    public async Task Challenged_Anonymous_LogsInformationWithoutAudit()
    {
        await _handler.HandleAsync(Next, _context, ReceiverPolicy, PolicyAuthorizationResult.Challenge());

        Assert.That(_logger.LatestRecord.Level, Is.EqualTo(LogLevel.Information));
        _audit.Verify(a => a.RecordAccessDenied(It.IsAny<AccessDeniedEntryDto>()), Times.Never);
        Assert.That(_context.Response.StatusCode, Is.EqualTo(401));
    }

    [Test]
    public async Task Success_CallsNextWithoutLogging()
    {
        _context.User = TestHelpers.Principal(2, "receiver", AppRoles.Receiver);

        await _handler.HandleAsync(Next, _context, ReceiverPolicy, PolicyAuthorizationResult.Success());

        Assert.That(_nextCalled, Is.True);
        Assert.That(_logger.Collector.Count, Is.EqualTo(0));
        _audit.Verify(a => a.RecordAccessDenied(It.IsAny<AccessDeniedEntryDto>()), Times.Never);
    }
}
