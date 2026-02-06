using Microsoft.EntityFrameworkCore;
using todoRefresher.Data;
using todoRefresher.Models.DTOs;
using todoRefresher.Models.Entities;
using TaskStatus = todoRefresher.Models.Entities.TaskStatus;

namespace todoRefresher.Services;

public class TaskService : ITaskService
{
    private readonly ApplicationDbContext _context;
    private readonly IAuditService _auditService;
    private readonly ILogger<TaskService> _logger;

    public TaskService(
        ApplicationDbContext context,
        IAuditService auditService,
        ILogger<TaskService> logger)
    {
        _context = context;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<TaskDto?> GetByIdAsync(int taskId, int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return null;

        var task = await _context.Tasks
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedToUser)
            .Include(t => t.Organization)
            .FirstOrDefaultAsync(t => t.Id == taskId);

        if (task == null) return null;

        // Check access based on role and organization
        if (!CanAccessTask(task, user))
        {
            await _auditService.LogAsync(userId, AuditActions.AccessDenied, "Task", taskId,
                "User attempted to access task without permission", success: false);
            return null;
        }

        await _auditService.LogAsync(userId, AuditActions.TaskView, "Task", taskId);
        return task.ToDto(userId, user.Role);
    }

    public async Task<TaskListResponseDto> GetTasksAsync(TaskFilterDto filter, int userId, Role userRole, int organizationId)
    {
        var query = _context.Tasks
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedToUser)
            .Include(t => t.Organization)
            .AsQueryable();

        // Apply access control based on role
        query = ApplyAccessFilter(query, userId, userRole, organizationId);

        // Apply search filter
        if (!string.IsNullOrEmpty(filter.SearchTerm))
        {
            var searchTerm = filter.SearchTerm.ToLower();
            query = query.Where(t =>
                t.Title.ToLower().Contains(searchTerm) ||
                (t.Description != null && t.Description.ToLower().Contains(searchTerm)));
        }

        // Apply status filter
        if (filter.Status.HasValue)
        {
            query = query.Where(t => t.Status == filter.Status.Value);
        }

        // Apply priority filter
        if (filter.Priority.HasValue)
        {
            query = query.Where(t => t.Priority == filter.Priority.Value);
        }

        // Apply category filter
        if (filter.Category.HasValue)
        {
            query = query.Where(t => t.Category == filter.Category.Value);
        }

        // Apply assigned user filter
        if (filter.AssignedToUserId.HasValue)
        {
            query = query.Where(t => t.AssignedToUserId == filter.AssignedToUserId.Value);
        }

        // Apply due date filters
        if (filter.DueDateFrom.HasValue)
        {
            query = query.Where(t => t.DueDate >= filter.DueDateFrom.Value);
        }

        if (filter.DueDateTo.HasValue)
        {
            query = query.Where(t => t.DueDate <= filter.DueDateTo.Value);
        }

        // Apply sorting
        query = ApplySorting(query, filter.SortBy, filter.SortDescending);

        var totalCount = await query.CountAsync();

        var tasks = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        return new TaskListResponseDto
        {
            Tasks = tasks.Select(t => t.ToDto(userId, userRole)).ToList(),
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<TaskDto> CreateAsync(TaskCreateDto dto, int userId, int organizationId)
    {
        var maxOrder = await _context.Tasks
            .Where(t => t.OrganizationId == organizationId)
            .MaxAsync(t => (int?)t.DisplayOrder) ?? 0;

        var task = new TaskItem
        {
            Title = dto.Title,
            Description = dto.Description,
            Status = dto.Status,
            Priority = dto.Priority,
            Category = dto.Category,
            DueDate = dto.DueDate,
            DisplayOrder = maxOrder + 1,
            CreatedByUserId = userId,
            AssignedToUserId = dto.AssignedToUserId,
            OrganizationId = organizationId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        // Reload with navigation properties
        task = await _context.Tasks
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedToUser)
            .Include(t => t.Organization)
            .FirstAsync(t => t.Id == task.Id);

        var user = await _context.Users.FindAsync(userId);
        await _auditService.LogAsync(userId, AuditActions.TaskCreate, "Task", task.Id,
            $"Created task: {task.Title}");

        _logger.LogInformation("Task created: {TaskId} by user {UserId}", task.Id, userId);

        return task.ToDto(userId, user!.Role);
    }

    public async Task<TaskDto?> UpdateAsync(int taskId, TaskUpdateDto dto, int userId, Role userRole)
    {
        var task = await _context.Tasks
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedToUser)
            .Include(t => t.Organization)
            .FirstOrDefaultAsync(t => t.Id == taskId);

        if (task == null) return null;

        // Check edit permission
        if (!CanEditTask(task, userId, userRole))
        {
            await _auditService.LogAsync(userId, AuditActions.AccessDenied, "Task", taskId,
                "User attempted to edit task without permission", success: false);
            return null;
        }

        var oldStatus = task.Status;

        task.Title = dto.Title;
        task.Description = dto.Description;
        task.Status = dto.Status;
        task.Priority = dto.Priority;
        task.Category = dto.Category;
        task.DueDate = dto.DueDate;
        task.AssignedToUserId = dto.AssignedToUserId;
        task.UpdatedAt = DateTime.UtcNow;

        // Track completion
        if (dto.Status == TaskStatus.Done && oldStatus != TaskStatus.Done)
        {
            task.CompletedAt = DateTime.UtcNow;
        }
        else if (dto.Status != TaskStatus.Done && oldStatus == TaskStatus.Done)
        {
            task.CompletedAt = null;
        }

        await _context.SaveChangesAsync();

        await _auditService.LogAsync(userId, AuditActions.TaskUpdate, "Task", taskId,
            $"Updated task: {task.Title}");

        _logger.LogInformation("Task updated: {TaskId} by user {UserId}", taskId, userId);

        return task.ToDto(userId, userRole);
    }

    public async Task<bool> DeleteAsync(int taskId, int userId, Role userRole)
    {
        var task = await _context.Tasks.FindAsync(taskId);
        if (task == null) return false;

        // Check delete permission
        if (!CanDeleteTask(task, userId, userRole))
        {
            await _auditService.LogAsync(userId, AuditActions.AccessDenied, "Task", taskId,
                "User attempted to delete task without permission", success: false);
            return false;
        }

        // Soft delete
        task.IsDeleted = true;
        task.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _auditService.LogAsync(userId, AuditActions.TaskDelete, "Task", taskId,
            $"Deleted task: {task.Title}");

        _logger.LogInformation("Task deleted: {TaskId} by user {UserId}", taskId, userId);

        return true;
    }

    public async Task<bool> UpdateStatusAsync(int taskId, TaskStatusUpdateDto dto, int userId, Role userRole)
    {
        var task = await _context.Tasks.FindAsync(taskId);
        if (task == null) return false;

        if (!CanEditTask(task, userId, userRole))
        {
            await _auditService.LogAsync(userId, AuditActions.AccessDenied, "Task", taskId,
                "User attempted to update task status without permission", success: false);
            return false;
        }

        var oldStatus = task.Status;
        task.Status = dto.Status;
        task.UpdatedAt = DateTime.UtcNow;

        if (dto.Status == TaskStatus.Done && oldStatus != TaskStatus.Done)
        {
            task.CompletedAt = DateTime.UtcNow;
        }
        else if (dto.Status != TaskStatus.Done && oldStatus == TaskStatus.Done)
        {
            task.CompletedAt = null;
        }

        await _context.SaveChangesAsync();

        await _auditService.LogAsync(userId, AuditActions.TaskStatusChange, "Task", taskId,
            $"Status changed from {oldStatus} to {dto.Status}");

        return true;
    }

    public async Task<bool> ReorderTasksAsync(TaskBulkReorderDto dto, int userId, Role userRole, int organizationId)
    {
        foreach (var item in dto.Tasks)
        {
            var task = await _context.Tasks.FindAsync(item.TaskId);
            if (task == null || task.OrganizationId != organizationId) continue;

            if (!CanEditTask(task, userId, userRole)) continue;

            task.DisplayOrder = item.DisplayOrder;
            if (item.Status.HasValue)
            {
                var oldStatus = task.Status;
                task.Status = item.Status.Value;

                if (item.Status.Value == TaskStatus.Done && oldStatus != TaskStatus.Done)
                {
                    task.CompletedAt = DateTime.UtcNow;
                }
                else if (item.Status.Value != TaskStatus.Done && oldStatus == TaskStatus.Done)
                {
                    task.CompletedAt = null;
                }
            }
            task.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        await _auditService.LogAsync(userId, AuditActions.TaskReorder, "Task", null,
            $"Reordered {dto.Tasks.Count} tasks");

        return true;
    }

    public async Task<TaskStatsDto> GetStatsAsync(int userId, Role userRole, int organizationId)
    {
        var query = _context.Tasks.AsQueryable();
        query = ApplyAccessFilter(query, userId, userRole, organizationId);

        var tasks = await query.ToListAsync();

        var stats = new TaskStatsDto
        {
            TotalTasks = tasks.Count,
            TodoCount = tasks.Count(t => t.Status == TaskStatus.Todo),
            InProgressCount = tasks.Count(t => t.Status == TaskStatus.InProgress),
            ReviewCount = tasks.Count(t => t.Status == TaskStatus.Review),
            DoneCount = tasks.Count(t => t.Status == TaskStatus.Done),
            OverdueCount = tasks.Count(t => t.DueDate.HasValue && t.DueDate < DateTime.UtcNow && t.Status != TaskStatus.Done),
            ByCategory = tasks.GroupBy(t => t.Category.ToString())
                .ToDictionary(g => g.Key, g => g.Count()),
            ByPriority = tasks.GroupBy(t => t.Priority.ToString())
                .ToDictionary(g => g.Key, g => g.Count())
        };

        return stats;
    }

    public async Task<List<User>> GetAssignableUsersAsync(int organizationId)
    {
        // Get users from the same organization and its parent/child organizations
        var org = await _context.Organizations
            .Include(o => o.ParentOrganization)
            .FirstOrDefaultAsync(o => o.Id == organizationId);

        if (org == null) return new List<User>();

        var orgIds = new List<int> { organizationId };

        // Include parent organization users
        if (org.ParentOrganizationId.HasValue)
        {
            orgIds.Add(org.ParentOrganizationId.Value);
        }

        // Include child organization users
        var childOrgs = await _context.Organizations
            .Where(o => o.ParentOrganizationId == organizationId)
            .Select(o => o.Id)
            .ToListAsync();

        orgIds.AddRange(childOrgs);

        return await _context.Users
            .Where(u => orgIds.Contains(u.OrganizationId) && u.IsActive)
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .ToListAsync();
    }

    private IQueryable<TaskItem> ApplyAccessFilter(IQueryable<TaskItem> query, int userId, Role userRole, int organizationId)
    {
        return userRole switch
        {
            // Owner can see all tasks in their org and child orgs
            Role.Owner => query.Where(t =>
                t.OrganizationId == organizationId ||
                t.Organization.ParentOrganizationId == organizationId),

            // Admin can see all tasks in their organization
            Role.Admin => query.Where(t => t.OrganizationId == organizationId),

            // Viewer can only see their own tasks or tasks assigned to them
            _ => query.Where(t =>
                t.CreatedByUserId == userId ||
                t.AssignedToUserId == userId)
        };
    }

    private static IQueryable<TaskItem> ApplySorting(IQueryable<TaskItem> query, string? sortBy, bool descending)
    {
        return sortBy?.ToLower() switch
        {
            "title" => descending ? query.OrderByDescending(t => t.Title) : query.OrderBy(t => t.Title),
            "status" => descending ? query.OrderByDescending(t => t.Status) : query.OrderBy(t => t.Status),
            "priority" => descending ? query.OrderByDescending(t => t.Priority) : query.OrderBy(t => t.Priority),
            "duedate" => descending ? query.OrderByDescending(t => t.DueDate) : query.OrderBy(t => t.DueDate),
            "displayorder" => descending ? query.OrderByDescending(t => t.DisplayOrder) : query.OrderBy(t => t.DisplayOrder),
            "updatedat" => descending ? query.OrderByDescending(t => t.UpdatedAt) : query.OrderBy(t => t.UpdatedAt),
            _ => descending ? query.OrderByDescending(t => t.CreatedAt) : query.OrderBy(t => t.CreatedAt)
        };
    }

    private bool CanAccessTask(TaskItem task, User user)
    {
        // Owner can access all tasks in their org hierarchy
        if (user.Role == Role.Owner)
        {
            return task.OrganizationId == user.OrganizationId ||
                   task.Organization?.ParentOrganizationId == user.OrganizationId;
        }

        // Admin can access all tasks in their organization
        if (user.Role == Role.Admin)
        {
            return task.OrganizationId == user.OrganizationId;
        }

        // Viewer can only access their own tasks or assigned tasks
        return task.CreatedByUserId == user.Id || task.AssignedToUserId == user.Id;
    }

    private bool CanEditTask(TaskItem task, int userId, Role userRole)
    {
        // Admin and Owner can edit any task in their access scope
        if (userRole >= Role.Admin) return true;

        // Creator can edit their own tasks
        if (task.CreatedByUserId == userId) return true;

        // Assignee can edit (status changes, etc.)
        if (task.AssignedToUserId == userId) return true;

        return false;
    }

    private bool CanDeleteTask(TaskItem task, int userId, Role userRole)
    {
        // Admin and Owner can delete any task
        if (userRole >= Role.Admin) return true;

        // Only creator can delete their own tasks
        return task.CreatedByUserId == userId;
    }
}
