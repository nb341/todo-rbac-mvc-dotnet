using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace todoRefresher.Models.Entities;

public class Organization
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    // Self-referencing for 2-level hierarchy (Parent -> Child)
    public int? ParentOrganizationId { get; set; }

    [ForeignKey(nameof(ParentOrganizationId))]
    public Organization? ParentOrganization { get; set; }

    public ICollection<Organization> ChildOrganizations { get; set; } = new List<Organization>();

    public ICollection<User> Users { get; set; } = new List<User>();

    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public bool IsActive { get; set; } = true;
}
