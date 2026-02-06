using System.Security.Claims;
using todoRefresher.Models.Entities;

namespace todoRefresher.Services;

public interface ICurrentUserService
{
    int? UserId { get; }
    string? Username { get; }
    string? Email { get; }
    Role? Role { get; }
    int? OrganizationId { get; }
    bool IsAuthenticated { get; }
    bool HasPermission(Permission permission);
    bool HasAtLeastRole(Role requiredRole);
}

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    public int? UserId
    {
        get
        {
            var claim = User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(claim, out var id) ? id : null;
        }
    }

    public string? Username => User?.FindFirst(ClaimTypes.Name)?.Value;

    public string? Email => User?.FindFirst(ClaimTypes.Email)?.Value;

    public Role? Role
    {
        get
        {
            var claim = User?.FindFirst(ClaimTypes.Role)?.Value;
            return Enum.TryParse<Role>(claim, out var role) ? role : null;
        }
    }

    public int? OrganizationId
    {
        get
        {
            var claim = User?.FindFirst("OrganizationId")?.Value;
            return int.TryParse(claim, out var id) ? id : null;
        }
    }

    public bool HasPermission(Permission permission)
    {
        if (!IsAuthenticated) return false;

        var permissions = User?.FindAll("Permission").Select(c => c.Value).ToList();
        return permissions?.Contains(permission.ToString()) ?? false;
    }

    public bool HasAtLeastRole(Role requiredRole)
    {
        if (!IsAuthenticated || !Role.HasValue) return false;
        return Role.Value.HasAtLeastRole(requiredRole);
    }
}
