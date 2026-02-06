using Microsoft.EntityFrameworkCore;
using todoRefresher.Models.Entities;

namespace todoRefresher.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Organization> Organizations { get; set; }
    public DbSet<TaskItem> Tasks { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<UserPermission> UserPermissions { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Organization configuration
        modelBuilder.Entity<Organization>(entity =>
        {
            entity.HasIndex(o => o.Name);

            // Self-referencing relationship for hierarchy
            entity.HasOne(o => o.ParentOrganization)
                .WithMany(o => o.ChildOrganizations)
                .HasForeignKey(o => o.ParentOrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // User configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(u => u.Username).IsUnique();
            entity.HasIndex(u => u.Email).IsUnique();

            entity.HasOne(u => u.Organization)
                .WithMany(o => o.Users)
                .HasForeignKey(u => u.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);

            // Store Role as string for readability
            entity.Property(u => u.Role)
                .HasConversion<string>()
                .HasMaxLength(50);
        });

        // TaskItem configuration
        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.HasIndex(t => t.Status);
            entity.HasIndex(t => t.Category);
            entity.HasIndex(t => t.CreatedAt);
            entity.HasIndex(t => new { t.OrganizationId, t.Status });

            entity.HasOne(t => t.CreatedByUser)
                .WithMany(u => u.CreatedTasks)
                .HasForeignKey(t => t.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.AssignedToUser)
                .WithMany(u => u.AssignedTasks)
                .HasForeignKey(t => t.AssignedToUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.Organization)
                .WithMany(o => o.Tasks)
                .HasForeignKey(t => t.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);

            // Store enums as strings
            entity.Property(t => t.Status)
                .HasConversion<string>()
                .HasMaxLength(50);

            entity.Property(t => t.Priority)
                .HasConversion<string>()
                .HasMaxLength(50);

            entity.Property(t => t.Category)
                .HasConversion<string>()
                .HasMaxLength(50);

            // Soft delete filter
            entity.HasQueryFilter(t => !t.IsDeleted);
        });

        // AuditLog configuration
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasIndex(a => a.Timestamp);
            entity.HasIndex(a => a.UserId);
            entity.HasIndex(a => a.Action);
            entity.HasIndex(a => new { a.EntityType, a.EntityId });

            entity.HasOne(a => a.User)
                .WithMany(u => u.AuditLogs)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // UserPermission configuration
        modelBuilder.Entity<UserPermission>(entity =>
        {
            entity.HasIndex(up => new { up.UserId, up.Permission, up.OrganizationId })
                .IsUnique();

            entity.Property(up => up.Permission)
                .HasConversion<string>()
                .HasMaxLength(50);

            entity.HasOne(up => up.User)
                .WithMany()
                .HasForeignKey(up => up.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(up => up.Organization)
                .WithMany()
                .HasForeignKey(up => up.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(up => up.GrantedByUser)
                .WithMany()
                .HasForeignKey(up => up.GrantedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
