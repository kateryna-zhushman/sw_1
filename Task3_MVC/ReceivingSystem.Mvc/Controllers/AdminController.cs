using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReceivingSystem.Bll.Services;
using ReceivingSystem.Mvc.Models;
using ReceivingSystem.Mvc.Security;

namespace ReceivingSystem.Mvc.Controllers;

/// <summary>
/// Журнал спроб доступу без привілегій — лише для адміністратора.
/// </summary>
[Authorize(Roles = AppRoles.Admin)]
public class AdminController(IAccessAuditService auditService, IMapper mapper) : Controller
{
    public const int PageSize = 100;

    // GET /Admin/AccessLog
    public IActionResult AccessLog()
    {
        var entries = auditService.GetLatest(PageSize);
        return View(mapper.Map<List<AccessLogEntryViewModel>>(entries));
    }
}
