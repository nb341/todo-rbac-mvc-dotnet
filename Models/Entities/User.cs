using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace todoRefresher.Models.Entities;

public class User
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    public Role Role { get; set; } = Role.Viewer;

    // Organization relationship
    public int OrganizationId { get; set; }

    [ForeignKey(nameof(OrganizationId))]
    public Organization Organization { get; set; } = null!;

    // Tasks created by this user
    public ICollection<TaskItem> CreatedTasks { get; set; } = new List<TaskItem>();

    // Tasks assigned to this user
    public ICollection<TaskItem> AssignedTasks { get; set; } = new List<TaskItem>();

    // Audit logs for this user
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? LastLoginAt { get; set; }

    public bool IsActive { get; set; } = true;

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}";

    /// <summary>
    /// Check if user has the specified permission based on role inheritance
    /// </summary>
    public bool HasPermission(Permission permission)
    {
        return Role.GetPermissions().Contains(permission);
    }

    /// <summary>
    /// Check if user has at least the specified role level
    /// </summary>
    public bool HasAtLeastRole(Role requiredRole)
    {
        return Role.HasAtLeastRole(requiredRole);
    }
}
