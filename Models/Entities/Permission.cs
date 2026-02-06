namespace todoRefresher.Models.Entities;

public enum Permission
{
    // Task permissions
    TaskRead = 1,
    TaskCreate = 2,
    TaskUpdate = 3,
    TaskDelete = 4,
    TaskListOwn = 5,
    TaskListOrganization = 6,
    TaskListAll = 7,

    // User management permissions
    UserManage = 10,

    // Organization management permissions
    OrganizationManage = 20,

    // Audit log permissions
    AuditLogRead = 30
}
