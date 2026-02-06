using todoRefresher.Models.DTOs;
using todoRefresher.Models.Entities;

namespace todoRefresher.Services;

public interface ITaskService
{
    Task<TaskDto?> GetByIdAsync(int taskId, int userId);
    Task<TaskListResponseDto> GetTasksAsync(TaskFilterDto filter, int userId, Role userRole, int organizationId);
    Task<TaskDto> CreateAsync(TaskCreateDto dto, int userId, int organizationId);
    Task<TaskDto?> UpdateAsync(int taskId, TaskUpdateDto dto, int userId, Role userRole);
    Task<bool> DeleteAsync(int taskId, int userId, Role userRole);
    Task<bool> UpdateStatusAsync(int taskId, TaskStatusUpdateDto dto, int userId, Role userRole);
    Task<bool> ReorderTasksAsync(TaskBulkReorderDto dto, int userId, Role userRole, int organizationId);
    Task<TaskStatsDto> GetStatsAsync(int userId, Role userRole, int organizationId);
    Task<List<User>> GetAssignableUsersAsync(int organizationId);
}
