using System.ComponentModel.DataAnnotations;
using todoRefresher.Models.Entities;
using TaskStatus = todoRefresher.Models.Entities.TaskStatus;

namespace todoRefresher.Models.DTOs;

public class TaskCreateDto
{
    [Required(ErrorMessage = "Title is required")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Title must be between 1 and 200 characters")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters")]
    public string? Description { get; set; }

    public TaskStatus Status { get; set; } = TaskStatus.Todo;

    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public TaskCategory Category { get; set; } = TaskCategory.Work;

    public DateTime? DueDate { get; set; }

    public int? AssignedToUserId { get; set; }
}

public class TaskUpdateDto
{
    [Required(ErrorMessage = "Title is required")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Title must be between 1 and 200 characters")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters")]
    public string? Description { get; set; }

    public TaskStatus Status { get; set; }

    public TaskPriority Priority { get; set; }

    public TaskCategory Category { get; set; }

    public DateTime? DueDate { get; set; }

    public int? AssignedToUserId { get; set; }
}

public class TaskStatusUpdateDto
{
    [Required]
    public TaskStatus Status { get; set; }
}

public class TaskReorderDto
{
    [Required]
    public int TaskId { get; set; }

    [Required]
    public int NewDisplayOrder { get; set; }

    public TaskStatus? NewStatus { get; set; }
}

public class TaskBulkReorderDto
{
    [Required]
    public List<TaskReorderItem> Tasks { get; set; } = new();
}

public class TaskReorderItem
{
    public int TaskId { get; set; }
    public int DisplayOrder { get; set; }
    public TaskStatus? Status { get; set; }
}

public class TaskDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public int DisplayOrder { get; set; }
    public int CreatedByUserId { get; set; }
    public string CreatedByUserName { get; set; } = string.Empty;
    public int? AssignedToUserId { get; set; }
    public string? AssignedToUserName { get; set; }
    public int OrganizationId { get; set; }
    public string OrganizationName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool IsOverdue { get; set; }
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
}

public class TaskFilterDto
{
    public string? SearchTerm { get; set; }
    public TaskStatus? Status { get; set; }
    public TaskPriority? Priority { get; set; }
    public TaskCategory? Category { get; set; }
    public int? AssignedToUserId { get; set; }
    public DateTime? DueDateFrom { get; set; }
    public DateTime? DueDateTo { get; set; }
    public string? SortBy { get; set; } = "CreatedAt";
    public bool SortDescending { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class TaskListResponseDto
{
    public List<TaskDto> Tasks { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;
}

public class TaskStatsDto
{
    public int TotalTasks { get; set; }
    public int TodoCount { get; set; }
    public int InProgressCount { get; set; }
    public int ReviewCount { get; set; }
    public int DoneCount { get; set; }
    public int OverdueCount { get; set; }
    public double CompletionPercentage => TotalTasks > 0 ? Math.Round((double)DoneCount / TotalTasks * 100, 1) : 0;
    public Dictionary<string, int> ByCategory { get; set; } = new();
    public Dictionary<string, int> ByPriority { get; set; } = new();
}

public static class TaskDtoExtensions
{
    public static TaskDto ToDto(this TaskItem task, int currentUserId, Role currentUserRole)
    {
        var canEdit = currentUserRole >= Role.Admin ||
                      task.CreatedByUserId == currentUserId ||
                      task.AssignedToUserId == currentUserId;

        var canDelete = currentUserRole >= Role.Admin ||
                        task.CreatedByUserId == currentUserId;

        return new TaskDto
        {
            Id = task.Id,
            Title = task.Title,
            Description = task.Description,
            Status = task.Status.ToString(),
            Priority = task.Priority.ToString(),
            Category = task.Category.ToString(),
            DueDate = task.DueDate,
            DisplayOrder = task.DisplayOrder,
            CreatedByUserId = task.CreatedByUserId,
            CreatedByUserName = task.CreatedByUser?.FullName ?? string.Empty,
            AssignedToUserId = task.AssignedToUserId,
            AssignedToUserName = task.AssignedToUser?.FullName,
            OrganizationId = task.OrganizationId,
            OrganizationName = task.Organization?.Name ?? string.Empty,
            CreatedAt = task.CreatedAt,
            UpdatedAt = task.UpdatedAt,
            CompletedAt = task.CompletedAt,
            IsOverdue = task.DueDate.HasValue && task.DueDate < DateTime.UtcNow && task.Status != TaskStatus.Done,
            CanEdit = canEdit,
            CanDelete = canDelete
        };
    }
}
