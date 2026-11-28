using System.Security.Claims;
using VillaSite360.Application.Common;

namespace VillaSite360.Api.Auth;

public sealed class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;
    private readonly Lazy<IReadOnlySet<string>> _permissions;
    private readonly Lazy<IReadOnlyList<string>> _roles;

    public HttpCurrentUser(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
        _permissions = new Lazy<IReadOnlySet<string>>(() =>
            User?.FindAll("perm").Select(c => c.Value).ToHashSet() ?? new HashSet<string>());
        _roles = new Lazy<IReadOnlyList<string>>(() =>
            User?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList() ?? new List<string>());
    }

    private ClaimsPrincipal? User => _accessor.HttpContext?.User;

    public long? UserId => long.TryParse(User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;
    public string? Email => User?.FindFirst(ClaimTypes.Email)?.Value;
    public long? SiteId => long.TryParse(User?.FindFirst("siteId")?.Value, out var id) ? id : null;
    public long? VillaId => long.TryParse(User?.FindFirst("villaId")?.Value, out var id) ? id : null;
    public string? FullName => User?.FindFirst(ClaimTypes.Name)?.Value;
    public IReadOnlySet<string> Permissions => _permissions.Value;
    public IReadOnlyList<string> Roles => _roles.Value;
    public bool IsSuperAdmin => Roles.Contains("SuperAdmin");
    public bool HasPermission(string permission) => IsSuperAdmin || Permissions.Contains(permission);
}
