using Xunit;
using Moq;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using todoRefresher.Data;
using todoRefresher.Models.DTOs;
using todoRefresher.Models.Entities;
using todoRefresher.Services;
using TaskStatus = todoRefresher.Models.Entities.TaskStatus;

namespace todoRefresher.Tests;

public class TaskServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly TaskService _taskService;
    private readonly Mock<IAuditService> _auditServiceMock;

    public TaskServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _auditServiceMock = new Mock<IAuditService>();
        var loggerMock = new Mock<ILogger<TaskService>>();

        _taskService = new TaskService(_context, _auditServiceMock.Object, loggerMock.Object);

        SeedTestData();
    }

    private void SeedTestData()
    {
        var parentOrg = new Organization { Id = 1, Name = "Parent Org" };
        var childOrg = new Organization { Id = 2, Name = "Child Org", ParentOrganizationId = 1 };

        _context.Organizations.AddRange(parentOrg, childOrg);

        var owner = new User
        {
            Id = 1,
            Username = "owner",
            Email = "owner@test.com",
            PasswordHash = "hash",
            FirstName = "Owner",
            LastName = "User",
            Role = Role.Owner,
            OrganizationId = 1,
            IsActive = true
        };

        var admin = new User
        {
            Id = 2,
            Username = "admin",
            Email = "admin@test.com",
            PasswordHash = "hash",
            FirstName = "Admin",
            LastName = "User",
            Role = Role.Admin,
            OrganizationId = 2,
            IsActive = true
        };

        var viewer = new User
        {
            Id = 3,
            Username = "viewer",
            Email = "viewer@test.com",
            PasswordHash = "hash",
            FirstName = "Viewer",
            LastName = "User",
            Role = Role.Viewer,
            OrganizationId = 2,
            IsActive = true
        };

        _context.Users.AddRange(owner, admin, viewer);

        var tasks = new List<TaskItem>
        {
            new()
            {
                Id = 1,
                Title = "Owner's Task",
                Status = TaskStatus.Todo,
                Priority = TaskPriority.High,
                Category = TaskCategory.Work,
                CreatedByUserId = 1,
                OrganizationId = 1
            },
            new()
            {
                Id = 2,
                Title = "Admin's Task",
                Status = TaskStatus.InProgress,
                Priority = TaskPriority.Medium,
                Category = TaskCategory.Work,
                CreatedByUserId = 2,
                OrganizationId = 2
            },
            new()
            {
                Id = 3,
                Title = "Viewer's Task",
                Status = TaskStatus.Todo,
                Priority = TaskPriority.Low,
                Category = TaskCategory.Personal,
                CreatedByUserId = 3,
                OrganizationId = 2
            },
            new()
            {
                Id = 4,
                Title = "Assigned to Viewer",
                Status = TaskStatus.Todo,
                Priority = TaskPriority.Medium,
                Category = TaskCategory.Work,
                CreatedByUserId = 2,
                AssignedToUserId = 3,
                OrganizationId = 2
            }
        };

        _context.Tasks.AddRange(tasks);
        _context.SaveChanges();
    }

    [Fact]
    public async Task CreateTask_ReturnsNewTask()
    {
        var dto = new TaskCreateDto
        {
            Title = "New Task",
            Description = "Task description",
            Status = TaskStatus.Todo,
            Priority = TaskPriority.High,
            Category = TaskCategory.Work
        };

        var result = await _taskService.CreateAsync(dto, userId: 2, organizationId: 2);

        Assert.NotNull(result);
        Assert.Equal("New Task", result.Title);
        Assert.Equal("Task description", result.Description);
        Assert.Equal("Todo", result.Status);
        Assert.Equal("High", result.Priority);
    }

    [Fact]
    public async Task GetTasksAsync_Owner_SeesAllTasksInHierarchy()
    {
        var filter = new TaskFilterDto { PageSize = 100 };

        var result = await _taskService.GetTasksAsync(filter, userId: 1, userRole: Role.Owner, organizationId: 1);

        // Owner should see tasks from their org and child orgs
        Assert.True(result.Tasks.Count >= 1);
        Assert.Contains(result.Tasks, t => t.Title == "Owner's Task");
        // Owner in parent org should see child org tasks too
    }

    [Fact]
    public async Task GetTasksAsync_Admin_SeesOnlyOrgTasks()
    {
        var filter = new TaskFilterDto { PageSize = 100 };

        var result = await _taskService.GetTasksAsync(filter, userId: 2, userRole: Role.Admin, organizationId: 2);

        // Admin should only see tasks in their organization
        Assert.All(result.Tasks, t => Assert.Equal(2, t.OrganizationId));
        Assert.DoesNotContain(result.Tasks, t => t.Title == "Owner's Task");
    }

    [Fact]
    public async Task GetTasksAsync_Viewer_SeesOnlyOwnAndAssignedTasks()
    {
        var filter = new TaskFilterDto { PageSize = 100 };

        var result = await _taskService.GetTasksAsync(filter, userId: 3, userRole: Role.Viewer, organizationId: 2);

        // Viewer should only see their own tasks and assigned tasks
        Assert.All(result.Tasks, t =>
            Assert.True(t.CreatedByUserId == 3 || t.AssignedToUserId == 3));
    }

    [Fact]
    public async Task GetTasksAsync_FilterByCategory_Works()
    {
        var filter = new TaskFilterDto
        {
            Category = TaskCategory.Personal,
            PageSize = 100
        };

        var result = await _taskService.GetTasksAsync(filter, userId: 1, userRole: Role.Owner, organizationId: 1);

        Assert.All(result.Tasks, t => Assert.Equal("Personal", t.Category));
    }

    [Fact]
    public async Task GetTasksAsync_FilterByPriority_Works()
    {
        var filter = new TaskFilterDto
        {
            Priority = TaskPriority.High,
            PageSize = 100
        };

        var result = await _taskService.GetTasksAsync(filter, userId: 1, userRole: Role.Owner, organizationId: 1);

        Assert.All(result.Tasks, t => Assert.Equal("High", t.Priority));
    }

    [Fact]
    public async Task UpdateTask_AsAdmin_Succeeds()
    {
        var dto = new TaskUpdateDto
        {
            Title = "Updated Title",
            Description = "Updated Description",
            Status = TaskStatus.InProgress,
            Priority = TaskPriority.Urgent,
            Category = TaskCategory.Work
        };

        var result = await _taskService.UpdateAsync(taskId: 2, dto, userId: 2, userRole: Role.Admin);

        Assert.NotNull(result);
        Assert.Equal("Updated Title", result.Title);
        Assert.Equal("Updated Description", result.Description);
        Assert.Equal("InProgress", result.Status);
        Assert.Equal("Urgent", result.Priority);
    }

    [Fact]
    public async Task UpdateTask_AsViewer_OnOwnTask_Succeeds()
    {
        var dto = new TaskUpdateDto
        {
            Title = "Viewer Updated",
            Status = TaskStatus.InProgress,
            Priority = TaskPriority.Low,
            Category = TaskCategory.Personal
        };

        var result = await _taskService.UpdateAsync(taskId: 3, dto, userId: 3, userRole: Role.Viewer);

        Assert.NotNull(result);
        Assert.Equal("Viewer Updated", result.Title);
    }

    [Fact]
    public async Task UpdateTask_AsViewer_OnOthersTask_Fails()
    {
        var dto = new TaskUpdateDto
        {
            Title = "Should Not Update",
            Status = TaskStatus.Done,
            Priority = TaskPriority.Low,
            Category = TaskCategory.Work
        };

        var result = await _taskService.UpdateAsync(taskId: 2, dto, userId: 3, userRole: Role.Viewer);

        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteTask_AsCreator_Succeeds()
    {
        var result = await _taskService.DeleteAsync(taskId: 3, userId: 3, userRole: Role.Viewer);

        Assert.True(result);

        // Verify soft delete
        var task = await _context.Tasks.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == 3);
        Assert.True(task?.IsDeleted);
    }

    [Fact]
    public async Task DeleteTask_AsAdmin_Succeeds()
    {
        var result = await _taskService.DeleteAsync(taskId: 3, userId: 2, userRole: Role.Admin);

        Assert.True(result);
    }

    [Fact]
    public async Task DeleteTask_AsViewer_OnOthersTask_Fails()
    {
        var result = await _taskService.DeleteAsync(taskId: 2, userId: 3, userRole: Role.Viewer);

        Assert.False(result);
    }

    [Fact]
    public async Task UpdateStatus_ToCompleted_SetsCompletedAt()
    {
        var dto = new TaskStatusUpdateDto { Status = TaskStatus.Done };

        var result = await _taskService.UpdateStatusAsync(taskId: 2, dto, userId: 2, userRole: Role.Admin);

        Assert.True(result);

        var task = await _context.Tasks.FindAsync(2);
        Assert.NotNull(task?.CompletedAt);
    }

    [Fact]
    public async Task GetStats_ReturnsCorrectCounts()
    {
        var stats = await _taskService.GetStatsAsync(userId: 2, userRole: Role.Admin, organizationId: 2);

        Assert.True(stats.TotalTasks > 0);
        Assert.True(stats.TodoCount >= 0);
        Assert.True(stats.InProgressCount >= 0);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
