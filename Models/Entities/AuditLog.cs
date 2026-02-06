using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace todoRefresher.Models.Entities;

public class AuditLog
{
    [Key]
    public int Id { get; set; }

    // User who performed the action
    public int UserId { get; set; }

    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;

    [Required]
    [MaxLength(100)]
    public string Action { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string EntityType { get; set; } = string.Empty;

    public int? EntityId { get; set; }

    [MaxLength(2000)]
    public string? Details { get; set; }

    [MaxLength(50)]
    public string? IpAddress { get; set; }

    [MaxLength(500)]
    public string? UserAgent { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public bool Success { get; set; } = true;

    [MaxLength(500)]
    public string? ErrorMessage { get; set; }
}

public static class AuditActions
{
    // Authentication actions
    public const string Login = "Login";
    public const string Logout = "Logout";
    public const string LoginFailed = "LoginFailed";

    // Task actions
    public const string TaskCreate = "TaskCreate";
    public const string TaskUpdate = "TaskUpdate";
    public const string TaskDelete = "TaskDelete";
    public const string TaskView = "TaskView";
    public const string TaskStatusChange = "TaskStatusChange";
    public const string TaskReorder = "TaskReorder";

    // User actions
    public const string UserCreate = "UserCreate";
    public const string UserUpdate = "UserUpdate";
    public const string UserDelete = "UserDelete";

    // Organization actions
    public const string OrganizationCreate = "OrganizationCreate";
    public const string OrganizationUpdate = "OrganizationUpdate";

    // Access control actions
    public const string AccessDenied = "AccessDenied";
    public const string PermissionCheck = "PermissionCheck";
}
