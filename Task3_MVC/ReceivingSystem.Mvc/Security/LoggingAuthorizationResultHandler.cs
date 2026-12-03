using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization.Policy;
using ReceivingSystem.Bll.Dto;
using ReceivingSystem.Bll.Services;

namespace ReceivingSystem.Mvc.Security;

/// <summary>
/// Обгортка над стандартним обробником результату авторизації. Коли [Authorize] відмовляє користувачу,
/// що увійшов, але не має потрібної ролі (403 Forbidden), записує спробу в журнал (ILogger, рівень Warning)
/// і в журнал аудиту (IAccessAuditService), який бачить адміністратор. Далі працює стандартна поведінка:
/// перенаправлення на /Account/AccessDenied або /Account/Login.
/// </summary>
public class LoggingAuthorizationResultHandler(
    ILogger<LoggingAuthorizationResultHandler> logger,
    AuthorizationMiddlewareResultHandler defaultHandler) : IAuthorizationMiddlewareResultHandler
{
    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden)
        {
            var user = context.User.Identity?.Name ?? "(unknown)";
            var roles = string.Join(",", context.User.FindAll(ClaimTypes.Role).Select(c => c.Value));
            var required = string.Join(",", policy.Requirements.OfType<RolesAuthorizationRequirement>()
                .SelectMany(r => r.AllowedRoles));

            // Структурований запис: User, Roles, RequiredRoles, Method, Path — окремі поля
            logger.LogWarning(
                "Access denied for user {User} with roles [{Roles}] to {Method} {Path}; required roles [{RequiredRoles}]",
                user, roles, context.Request.Method, context.Request.Path.Value, required);

            // Сервіс аудиту — Scoped, тому береться з контейнера поточного запиту
            var audit = context.RequestServices.GetService<IAccessAuditService>();
            audit?.RecordAccessDenied(new AccessDeniedEntryDto
            {
                Username = user,
                Roles = roles,
                Method = context.Request.Method,
                Path = context.Request.Path.Value + context.Request.QueryString.Value,
                IpAddress = context.Connection.RemoteIpAddress?.ToString()
            });
        }
        else if (authorizeResult.Challenged)
        {
            // Анонімний запит до захищеної сторінки — не порушення, а звичайне перенаправлення на вхід
            logger.LogInformation("Anonymous request to {Method} {Path} redirected to login",
                context.Request.Method, context.Request.Path.Value);
        }

        await defaultHandler.HandleAsync(next, context, policy, authorizeResult);
    }
}
