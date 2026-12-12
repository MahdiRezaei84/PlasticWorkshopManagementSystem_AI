using Microsoft.AspNetCore.Http;
using Workshop.Application.Common;

namespace Workshop.Infrastructure.Common;

/// <summary>
/// Reads the logged-in user's name. Falls back to <see cref="SystemUserName"/> when no user is signed in (e.g. seeding).
/// </summary>
public sealed class CurrentUserService : ICurrentUserService
{
    public const string SystemUserName = "system";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string UserName
    {
        get
        {
            var name = _httpContextAccessor.HttpContext?.User.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemUserName : name;
        }
    }
}
