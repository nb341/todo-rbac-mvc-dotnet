using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace todoRefresher.Models.Entities;

/// <summary>
/// Explicit permission assignment beyond role-based permissions.
/// Allows for fine-grained access control.
/// </summary>
public class UserPermission
{
    [Key]
    public int Id { get; set; }

    public int UserId { get; set; }

    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;

    [Required]
    public Permission Permission { get; set; }

    // Optional: scope permission to a specific organization
    public int? OrganizationId { get; set; }

    [ForeignKey(nameof(OrganizationId))]
    public Organization? Organization { get; set; }

    // Who granted this permission
    public int GrantedByUserId { get; set; }

    [ForeignKey(nameof(GrantedByUserId))]
    public User GrantedByUser { get; set; } = null!;

    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ExpiresAt { get; set; }

    public bool IsActive { get; set; } = true;
}
