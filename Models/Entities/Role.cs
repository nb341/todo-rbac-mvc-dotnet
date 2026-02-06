namespace todoRefresher.Models.Entities;

public enum Role
{
    Viewer = 0,
    Admin = 1,
    Owner = 2
}

public static class RoleExtensions
{
    /// <summary>
    /// Check if the role has at least the required permission level
    /// Role hierarchy: Owner > Admin > Viewer
    /// </summary>
    public static bool HasAtLeastRole(this Role userRole, Role requiredRole)
    {
        return (int)userRole >= (int)requiredRole;
    }

    /// <summary>
    /// Get all permissions for a given role (role inheritance)
    /// </summary>
    public static IEnumerable<Permission> GetPermissions(this Role role)
    {
        var permissions = new List<Permission>();

        // Viewer permissions
        permissions.Add(Permission.TaskRead);
        permissions.Add(Permission.TaskListOwn);

        if (role >= Role.Admin)
        {
            // Admin permissions (includes Viewer)
            permissions.Add(Permission.TaskCreate);
            permissions.Add(Permission.TaskUpdate);
            permissions.Add(Permission.TaskDelete);
            permissions.Add(Permission.TaskListOrganization);
            permissions.Add(Permission.AuditLogRead);
        }

        if (role >= Role.Owner)
        {
            // Owner permissions (includes Admin)
            permissions.Add(Permission.UserManage);
            permissions.Add(Permission.OrganizationManage);
            permissions.Add(Permission.TaskListAll);
        }

        return permissions;
    }
}
