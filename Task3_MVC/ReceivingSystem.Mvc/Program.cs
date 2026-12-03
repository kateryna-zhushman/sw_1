using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.Extensions.WebEncoders;
using ReceivingSystem.Bll.Mapping;
using ReceivingSystem.Bll.Security;
using ReceivingSystem.Bll.Services;
using ReceivingSystem.Dal.Interfaces;
using ReceivingSystem.Dal.Sql;
using ReceivingSystem.Mvc.Data;
using ReceivingSystem.Mvc.Filters;
using ReceivingSystem.Mvc.Mapping;
using ReceivingSystem.Mvc.Security;

var builder = WebApplication.CreateBuilder(args);

// MVC + глобальний фільтр журналювання помилок валідації
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<LogInvalidModelStateFilter>();
});

// Кирилиця в HTML виводиться як є, а не як &#x...; (зручніше читати код сторінки)
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

// ---------- Корінь композиції (DI) ----------
var connectionString = builder.Configuration.GetConnectionString("Receiving") ?? string.Empty;

// DAL: дані зберігаються в пам'яті, тому Singleton — один «склад» на весь застосунок
builder.Services.AddSingleton<ICategoryDal>(_ => new CategoryDal(connectionString));
builder.Services.AddSingleton<IProductDal>(_ => new ProductDal(connectionString));
builder.Services.AddSingleton<IReceiptDal>(_ => new ReceiptDal(connectionString));
builder.Services.AddSingleton<IUserDal>(_ => new UserDal(connectionString));
builder.Services.AddSingleton<IRoleDal>(_ => new RoleDal(connectionString));
builder.Services.AddSingleton<IAccessDeniedLogDal>(_ => new AccessDeniedLogDal(connectionString));

// Службові сервіси без стану
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();

// BL: Scoped — новий екземпляр на кожен HTTP-запит
builder.Services.AddScoped<IReceiverService, ReceiverService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAccessAuditService, AccessAuditService>();

// AutoMapper: сутності → DTO (BL) і DTO → моделі представлень (MVC); IMapper приходить у конструктори
builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddProfile<EntityToDtoProfile>();
    cfg.AddProfile<DtoToViewModelProfile>();
});

// ---------- Автентифікація й авторизація ----------
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";

        options.Cookie.Name = "ReceivingSystem.Auth";
        options.Cookie.HttpOnly = true;                           // JavaScript не прочитає cookie
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;  // лише через HTTPS (localhost браузери вважають безпечним)
        options.Cookie.SameSite = SameSiteMode.Lax;

        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

// Журналювання відмов у доступі: власний обробник результату авторизації поверх стандартного
builder.Services.AddSingleton<AuthorizationMiddlewareResultHandler>();
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, LoggingAuthorizationResultHandler>();

// Сесія користувача: Scoped, бо кожен запит має власного користувача
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IWebUserSession, CookieUserSession>();

var app = builder.Build();

// Демонстраційні користувачі (admin, receiver, viewer)
DemoUserSeeder.Seed(app.Services);

// ---------- Конвеєр ----------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// 404/400 без тіла → сторінка /Home/StatusCode?code=404
app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Спершу автентифікація (cookie → User), потім авторизація ([Authorize] перевіряє User)
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Для інтеграційних тестів (WebApplicationFactory<Program>)
public partial class Program;
