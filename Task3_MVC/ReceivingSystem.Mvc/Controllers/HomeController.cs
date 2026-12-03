using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ReceivingSystem.Mvc.Models;

namespace ReceivingSystem.Mvc.Controllers;

public class HomeController(ILogger<HomeController> logger) : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    // Сюди UseExceptionHandler надсилає запит з необробленим винятком (лише поза Development)
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    // GET /Home/StatusCode?code=404 — сюди UseStatusCodePagesWithReExecute надсилає відповіді 4xx/5xx без тіла
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public new IActionResult StatusCode(int code)
    {
        var feature = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
        logger.LogInformation("Status code {StatusCode} for {Path}", code, feature?.OriginalPath);
        return View(new StatusCodeViewModel { StatusCode = code, OriginalPath = feature?.OriginalPath });
    }
}
