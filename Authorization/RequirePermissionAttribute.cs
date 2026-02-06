using Microsoft.AspNetCore.Authorization;
using todoRefresher.Models.Entities;

namespace todoRefresher.Authorization;

/// <summary>
/// Attribute to require a specific permission for an action/controller
/// </summary>
public class RequirePermissionAttribute : AuthorizeAttribute
{
    public RequirePermissionAttribute(Permission permission)
        : base(policy: $"Permission:{permission}")
    {
    }
}

/// <summary>
/// Attribute to require a minimum role level for an action/controller
/// </summary>
public class RequireRoleAttribute : AuthorizeAttribute
{
    public RequireRoleAttribute(Role minimumRole)
        : base(policy: $"MinRole:{minimumRole}")
    {
    }
}
