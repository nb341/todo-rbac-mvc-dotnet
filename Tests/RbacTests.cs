using Xunit;
using todoRefresher.Models.Entities;

namespace todoRefresher.Tests;

public class RbacTests
{
    [Fact]
    public void Viewer_HasBasicPermissions()
    {
        var permissions = Role.Viewer.GetPermissions().ToList();

        Assert.Contains(Permission.TaskRead, permissions);
        Assert.Contains(Permission.TaskListOwn, permissions);
        Assert.DoesNotContain(Permission.TaskCreate, permissions);
        Assert.DoesNotContain(Permission.TaskDelete, permissions);
        Assert.DoesNotContain(Permission.AuditLogRead, permissions);
    }

    [Fact]
    public void Admin_HasExtendedPermissions()
    {
        var permissions = Role.Admin.GetPermissions().ToList();

        // Admin should have viewer permissions
        Assert.Contains(Permission.TaskRead, permissions);
        Assert.Contains(Permission.TaskListOwn, permissions);

        // Admin should have additional permissions
        Assert.Contains(Permission.TaskCreate, permissions);
        Assert.Contains(Permission.TaskUpdate, permissions);
        Assert.Contains(Permission.TaskDelete, permissions);
        Assert.Contains(Permission.TaskListOrganization, permissions);
        Assert.Contains(Permission.AuditLogRead, permissions);

        // Admin should NOT have owner-only permissions
        Assert.DoesNotContain(Permission.UserManage, permissions);
        Assert.DoesNotContain(Permission.OrganizationManage, permissions);
    }

    [Fact]
    public void Owner_HasAllPermissions()
    {
        var permissions = Role.Owner.GetPermissions().ToList();

        // Owner should have all permissions
        Assert.Contains(Permission.TaskRead, permissions);
        Assert.Contains(Permission.TaskCreate, permissions);
        Assert.Contains(Permission.TaskUpdate, permissions);
        Assert.Contains(Permission.TaskDelete, permissions);
        Assert.Contains(Permission.TaskListOwn, permissions);
        Assert.Contains(Permission.TaskListOrganization, permissions);
        Assert.Contains(Permission.TaskListAll, permissions);
        Assert.Contains(Permission.UserManage, permissions);
        Assert.Contains(Permission.OrganizationManage, permissions);
        Assert.Contains(Permission.AuditLogRead, permissions);
    }

    [Theory]
    [InlineData(Role.Owner, Role.Owner, true)]
    [InlineData(Role.Owner, Role.Admin, true)]
    [InlineData(Role.Owner, Role.Viewer, true)]
    [InlineData(Role.Admin, Role.Owner, false)]
    [InlineData(Role.Admin, Role.Admin, true)]
    [InlineData(Role.Admin, Role.Viewer, true)]
    [InlineData(Role.Viewer, Role.Owner, false)]
    [InlineData(Role.Viewer, Role.Admin, false)]
    [InlineData(Role.Viewer, Role.Viewer, true)]
    public void RoleHierarchy_WorksCorrectly(Role userRole, Role requiredRole, bool expected)
    {
        var result = userRole.HasAtLeastRole(requiredRole);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void User_HasPermission_BasedOnRole()
    {
        var viewer = new User { Role = Role.Viewer };
        var admin = new User { Role = Role.Admin };
        var owner = new User { Role = Role.Owner };

        // Viewer checks
        Assert.True(viewer.HasPermission(Permission.TaskRead));
        Assert.False(viewer.HasPermission(Permission.TaskCreate));
        Assert.False(viewer.HasPermission(Permission.AuditLogRead));

        // Admin checks
        Assert.True(admin.HasPermission(Permission.TaskRead));
        Assert.True(admin.HasPermission(Permission.TaskCreate));
        Assert.True(admin.HasPermission(Permission.AuditLogRead));
        Assert.False(admin.HasPermission(Permission.UserManage));

        // Owner checks
        Assert.True(owner.HasPermission(Permission.TaskRead));
        Assert.True(owner.HasPermission(Permission.TaskCreate));
        Assert.True(owner.HasPermission(Permission.AuditLogRead));
        Assert.True(owner.HasPermission(Permission.UserManage));
    }

    [Fact]
    public void User_HasAtLeastRole_WorksCorrectly()
    {
        var viewer = new User { Role = Role.Viewer };
        var admin = new User { Role = Role.Admin };
        var owner = new User { Role = Role.Owner };

        Assert.True(viewer.HasAtLeastRole(Role.Viewer));
        Assert.False(viewer.HasAtLeastRole(Role.Admin));
        Assert.False(viewer.HasAtLeastRole(Role.Owner));

        Assert.True(admin.HasAtLeastRole(Role.Viewer));
        Assert.True(admin.HasAtLeastRole(Role.Admin));
        Assert.False(admin.HasAtLeastRole(Role.Owner));

        Assert.True(owner.HasAtLeastRole(Role.Viewer));
        Assert.True(owner.HasAtLeastRole(Role.Admin));
        Assert.True(owner.HasAtLeastRole(Role.Owner));
    }
}
