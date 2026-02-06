using Microsoft.AspNetCore.Authorization;
using todoRefresher.Models.Entities;

namespace todoRefresher.Authorization;

public class MinimumRoleRequirement : IAuthorizationRequirement
{
    public Role MinimumRole { get; }

    public MinimumRoleRequirement(Role minimumRole)
    {
        MinimumRole = minimumRole;
    }
}

public class MinimumRoleHandler : AuthorizationHandler<MinimumRoleRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        MinimumRoleRequirement requirement)
    {
        var roleClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

        if (!string.IsNullOrEmpty(roleClaim) && Enum.TryParse<Role>(roleClaim, out var userRole))
        {
            if (userRole.HasAtLeastRole(requirement.MinimumRole))
            {
                context.Succeed(requirement);
            }
        }

        return Task.CompletedTask;
    }
}
