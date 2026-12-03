using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using ReceivingSystem.Bll.Dto;

namespace ReceivingSystem.Mvc.Security;

public class CookieUserSession(IHttpContextAccessor httpContextAccessor, TimeProvider timeProvider) : IWebUserSession
{
    // «Запам'ятати мене»: cookie переживає закриття браузера і живе стільки днів
    public static readonly TimeSpan RememberMeDuration = TimeSpan.FromDays(14);

    private HttpContext HttpContext => httpContextAccessor.HttpContext
        ?? throw new InvalidOperationException("CookieUserSession використовується поза HTTP-запитом.");

    public bool IsAuthenticated => CurrentUser != null;

    public UserDto? CurrentUser
    {
        get
        {
            var principal = HttpContext.User;
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (principal.Identity?.IsAuthenticated != true || userId == null)
            {
                return null;
            }

            return new UserDto
            {
                Id = int.Parse(userId, CultureInfo.InvariantCulture),
                Username = principal.Identity.Name ?? string.Empty,
                RoleName = principal.FindFirstValue(ClaimTypes.Role) ?? string.Empty
            };
        }
    }

    public Task SignInAsync(UserDto user, bool isPersistent)
    {
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.Name, user.Username),
            // Роль — твердження в cookie; її перевіряють [Authorize(Roles = ...)] і User.IsInRole
            new(ClaimTypes.Role, user.RoleName)
        ];

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var properties = new AuthenticationProperties { IsPersistent = isPersistent };
        if (isPersistent)
        {
            properties.ExpiresUtc = timeProvider.GetUtcNow().Add(RememberMeDuration);
        }

        return HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), properties);
    }

    public Task SignOutAsync() => HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
}
