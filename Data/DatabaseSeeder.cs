using todoRefresher.Models.Entities;
using TaskStatus = todoRefresher.Models.Entities.TaskStatus;

namespace todoRefresher.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context, ILogger logger)
    {
        // Check if already seeded
        if (context.Organizations.Any())
        {
            logger.LogInformation("Database already seeded");
            return;
        }

        logger.LogInformation("Seeding database...");

        // Create organizations (2-level hierarchy)
        var parentOrg = new Organization
        {
            Name = "Acme Corporation",
            Description = "Parent organization",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        context.Organizations.Add(parentOrg);
        await context.SaveChangesAsync();

        var childOrg1 = new Organization
        {
            Name = "Engineering Department",
            Description = "Software engineering team",
            ParentOrganizationId = parentOrg.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var childOrg2 = new Organization
        {
            Name = "Marketing Department",
            Description = "Marketing and sales team",
            ParentOrganizationId = parentOrg.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        context.Organizations.AddRange(childOrg1, childOrg2);
        await context.SaveChangesAsync();

        // Create users with different roles
        var ownerUser = new User
        {
            Username = "owner",
            Email = "owner@acme.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
            FirstName = "John",
            LastName = "Owner",
            Role = Role.Owner,
            OrganizationId = parentOrg.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var adminUser = new User
        {
            Username = "admin",
            Email = "admin@acme.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
            FirstName = "Jane",
            LastName = "Admin",
            Role = Role.Admin,
            OrganizationId = childOrg1.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var viewerUser = new User
        {
            Username = "viewer",
            Email = "viewer@acme.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
            FirstName = "Bob",
            LastName = "Viewer",
            Role = Role.Viewer,
            OrganizationId = childOrg1.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var marketingAdmin = new User
        {
            Username = "marketing",
            Email = "marketing@acme.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
            FirstName = "Alice",
            LastName = "Marketing",
            Role = Role.Admin,
            OrganizationId = childOrg2.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        context.Users.AddRange(ownerUser, adminUser, viewerUser, marketingAdmin);
        await context.SaveChangesAsync();

        // Create sample tasks
        var tasks = new List<TaskItem>
        {
            // Engineering tasks
            new()
            {
                Title = "Implement user authentication",
                Description = "Set up JWT-based authentication system with login/logout functionality",
                Status = TaskStatus.Done,
                Priority = TaskPriority.High,
                Category = TaskCategory.Work,
                DueDate = DateTime.UtcNow.AddDays(-2),
                DisplayOrder = 1,
                CreatedByUserId = adminUser.Id,
                AssignedToUserId = viewerUser.Id,
                OrganizationId = childOrg1.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-10),
                UpdatedAt = DateTime.UtcNow.AddDays(-1),
                CompletedAt = DateTime.UtcNow.AddDays(-1)
            },
            new()
            {
                Title = "Design database schema",
                Description = "Create ERD and implement database migrations for the task management system",
                Status = TaskStatus.Done,
                Priority = TaskPriority.High,
                Category = TaskCategory.Work,
                DueDate = DateTime.UtcNow.AddDays(-5),
                DisplayOrder = 2,
                CreatedByUserId = adminUser.Id,
                OrganizationId = childOrg1.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-12),
                UpdatedAt = DateTime.UtcNow.AddDays(-5),
                CompletedAt = DateTime.UtcNow.AddDays(-5)
            },
            new()
            {
                Title = "Build task dashboard UI",
                Description = "Create responsive dashboard with TailwindCSS, including drag-and-drop functionality",
                Status = TaskStatus.InProgress,
                Priority = TaskPriority.High,
                Category = TaskCategory.Work,
                DueDate = DateTime.UtcNow.AddDays(3),
                DisplayOrder = 3,
                CreatedByUserId = adminUser.Id,
                AssignedToUserId = viewerUser.Id,
                OrganizationId = childOrg1.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-5),
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Title = "Implement RBAC system",
                Description = "Set up role-based access control with Owner, Admin, and Viewer roles",
                Status = TaskStatus.Review,
                Priority = TaskPriority.Urgent,
                Category = TaskCategory.Work,
                DueDate = DateTime.UtcNow.AddDays(1),
                DisplayOrder = 4,
                CreatedByUserId = adminUser.Id,
                OrganizationId = childOrg1.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-7),
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Title = "Write unit tests",
                Description = "Add comprehensive unit tests for authentication and RBAC logic",
                Status = TaskStatus.Todo,
                Priority = TaskPriority.Medium,
                Category = TaskCategory.Work,
                DueDate = DateTime.UtcNow.AddDays(7),
                DisplayOrder = 5,
                CreatedByUserId = adminUser.Id,
                AssignedToUserId = viewerUser.Id,
                OrganizationId = childOrg1.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-3),
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Title = "Code review session",
                Description = "Review pull requests and provide feedback",
                Status = TaskStatus.Todo,
                Priority = TaskPriority.Low,
                Category = TaskCategory.Work,
                DueDate = DateTime.UtcNow.AddDays(2),
                DisplayOrder = 6,
                CreatedByUserId = viewerUser.Id,
                OrganizationId = childOrg1.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-1),
                UpdatedAt = DateTime.UtcNow
            },

            // Marketing tasks
            new()
            {
                Title = "Create marketing campaign",
                Description = "Design and launch Q1 marketing campaign for new product",
                Status = TaskStatus.InProgress,
                Priority = TaskPriority.High,
                Category = TaskCategory.Work,
                DueDate = DateTime.UtcNow.AddDays(14),
                DisplayOrder = 1,
                CreatedByUserId = marketingAdmin.Id,
                OrganizationId = childOrg2.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-5),
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Title = "Update website content",
                Description = "Refresh homepage and product pages with new copy",
                Status = TaskStatus.Todo,
                Priority = TaskPriority.Medium,
                Category = TaskCategory.Work,
                DueDate = DateTime.UtcNow.AddDays(10),
                DisplayOrder = 2,
                CreatedByUserId = marketingAdmin.Id,
                OrganizationId = childOrg2.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-2),
                UpdatedAt = DateTime.UtcNow
            },

            // Personal tasks for viewer
            new()
            {
                Title = "Complete online course",
                Description = "Finish the advanced TypeScript course",
                Status = TaskStatus.InProgress,
                Priority = TaskPriority.Medium,
                Category = TaskCategory.Education,
                DueDate = DateTime.UtcNow.AddDays(30),
                DisplayOrder = 7,
                CreatedByUserId = viewerUser.Id,
                OrganizationId = childOrg1.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-15),
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Title = "Gym workout",
                Description = "Complete weekly workout routine",
                Status = TaskStatus.Todo,
                Priority = TaskPriority.Low,
                Category = TaskCategory.Health,
                DueDate = DateTime.UtcNow.AddDays(1),
                DisplayOrder = 8,
                CreatedByUserId = viewerUser.Id,
                OrganizationId = childOrg1.Id,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },

            // Owner's tasks
            new()
            {
                Title = "Quarterly review meeting",
                Description = "Prepare and conduct Q1 performance review with all department heads",
                Status = TaskStatus.Todo,
                Priority = TaskPriority.High,
                Category = TaskCategory.Work,
                DueDate = DateTime.UtcNow.AddDays(5),
                DisplayOrder = 1,
                CreatedByUserId = ownerUser.Id,
                OrganizationId = parentOrg.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-3),
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Title = "Budget planning",
                Description = "Review and approve department budgets for next quarter",
                Status = TaskStatus.InProgress,
                Priority = TaskPriority.Urgent,
                Category = TaskCategory.Finance,
                DueDate = DateTime.UtcNow.AddDays(7),
                DisplayOrder = 2,
                CreatedByUserId = ownerUser.Id,
                OrganizationId = parentOrg.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-5),
                UpdatedAt = DateTime.UtcNow
            }
        };

        context.Tasks.AddRange(tasks);
        await context.SaveChangesAsync();

        logger.LogInformation("Database seeded successfully with {OrgCount} organizations, {UserCount} users, and {TaskCount} tasks",
            3, 4, tasks.Count);
    }
}
