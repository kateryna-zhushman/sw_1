using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ReceivingSystem.Mvc.Mapping;

namespace ReceivingSystem.Mvc.Tests;

internal static class TestHelpers
{
    // Справжній профіль AutoMapper: мапінг теж частина того, що перевіряємо
    public static IMapper CreateMapper() =>
        new MapperConfiguration(cfg => cfg.AddProfile<DtoToViewModelProfile>(), NullLoggerFactory.Instance).CreateMapper();

    // ClaimsPrincipal у вигляді, який відновлює UseAuthentication з cookie
    public static ClaimsPrincipal Principal(int id, string name, string role) =>
        new(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, id.ToString()),
            new Claim(ClaimTypes.Name, name),
            new Claim(ClaimTypes.Role, role)
        ], authenticationType: "Test"));

    // User і TempData контролер отримує від MVC; у модульному тесті задаємо їх самі
    public static void Attach(Controller controller, ClaimsPrincipal? user = null)
    {
        var httpContext = new DefaultHttpContext { User = user ?? new ClaimsPrincipal(new ClaimsIdentity()) };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
    }
}
