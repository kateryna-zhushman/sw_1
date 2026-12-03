using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ReceivingSystem.Bll.Services;

namespace ReceivingSystem.Mvc.Tests;

/// <summary>
/// Інтеграційні тести: весь сайт у пам'яті (маршрутизація, [Authorize], cookie, антифорджері-токени, валідація).
/// </summary>
[TestFixture]
public partial class IntegrationTests
{
    private WebApplicationFactory<Program> _factory = null!;

    [SetUp]
    public void SetUp() => _factory = new WebApplicationFactory<Program>();

    [TearDown]
    public void TearDown() => _factory.Dispose();

    // HTTPS, бо cookie автентифікації має атрибут Secure; перенаправлення перевіряємо самі
    private HttpClient CreateClient() => _factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenRegex();

    private static async Task<string> GetTokenAsync(HttpClient client, string url)
    {
        var html = await client.GetStringAsync(url);
        return TokenRegex().Match(html).Groups[1].Value;
    }

    private static async Task LoginAsync(HttpClient client, string login, string password)
    {
        var token = await GetTokenAsync(client, "/Account/Login");
        var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Username"] = login,
            ["Password"] = password,
            ["__RequestVerificationToken"] = token
        }));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect), "Вхід успішний");
    }

    [Test]
    public async Task Anonymous_ReceiptsPage_RedirectsToLogin()
    {
        var response = await CreateClient().GetAsync("/Receipts");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location!.PathAndQuery, Does.StartWith("/Account/Login?ReturnUrl=%2FReceipts"));
    }

    [Test]
    public async Task Viewer_CreatePage_IsDeniedAndAttemptIsAudited()
    {
        var client = CreateClient();
        await LoginAsync(client, "viewer", "viewer123");

        var list = await client.GetAsync("/Receipts");
        var create = await client.GetAsync("/Receipts/Create");

        Assert.That(list.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Переглядати можна");
        Assert.That(create.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(create.Headers.Location!.PathAndQuery, Does.StartWith("/Account/AccessDenied"));

        using var scope = _factory.Services.CreateScope();
        var entry = scope.ServiceProvider.GetRequiredService<IAccessAuditService>().GetLatest().Single();
        Assert.That(entry.Username, Is.EqualTo("viewer"));
        Assert.That(entry.Path, Is.EqualTo("/Receipts/Create"));
    }

    [Test]
    public async Task Receiver_CanCreateReceipt_ButCannotOpenAccessLog()
    {
        var client = CreateClient();
        await LoginAsync(client, "receiver", "receiver123");

        var token = await GetTokenAsync(client, "/Receipts/Create");
        var post = await client.PostAsync("/Receipts/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["ProductId"] = "101",
            ["Quantity"] = "30",
            ["ReceivedAt"] = "2026-01-15T09:30",
            ["Supplier"] = "Хлібзавод №1",
            ["InvoiceNumber"] = "ТН-1",
            ["__RequestVerificationToken"] = token
        }));
        Assert.That(post.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));

        var html = await client.GetStringAsync("/Receipts?search=хліб");
        Assert.That(html, Does.Contain("Хлібзавод №1"));
        Assert.That(html, Does.Contain("receiver"));

        var admin = await client.GetAsync("/Admin/AccessLog");
        Assert.That(admin.Headers.Location!.PathAndQuery, Does.StartWith("/Account/AccessDenied"));
    }

    [Test]
    public async Task Receiver_InvalidForm_ReturnsFormWithValidationErrors()
    {
        var client = CreateClient();
        await LoginAsync(client, "receiver", "receiver123");

        var token = await GetTokenAsync(client, "/Receipts/Create");
        var post = await client.PostAsync("/Receipts/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["ProductId"] = "101",
            ["Quantity"] = "0",
            ["ReceivedAt"] = "2026-01-15T09:30",
            ["Supplier"] = "",
            ["__RequestVerificationToken"] = token
        }));

        var html = await post.Content.ReadAsStringAsync();
        Assert.That(post.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("Кількість має бути в межах 1–100000."));
        Assert.That(html, Does.Contain("Вкажіть постачальника."));
    }

    [Test]
    public async Task Admin_SeesAccessLog()
    {
        var client = CreateClient();
        await LoginAsync(client, "admin", "admin123");

        var response = await client.GetAsync("/Admin/AccessLog");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}
