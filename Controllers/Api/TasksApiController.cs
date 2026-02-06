using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using todoRefresher.Authorization;
using todoRefresher.Models.DTOs;
using todoRefresher.Models.Entities;
using todoRefresher.Services;

namespace todoRefresher.Controllers.Api;

[Route("api/tasks")]
[ApiController]
[Authorize]
public class TasksApiController : ControllerBase
{
    private readonly ITaskService _taskService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ILogger<TasksApiController> _logger;

    public TasksApiController(
        ITaskService taskService,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ILogger<TasksApiController> logger)
    {
        _taskService = taskService;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _logger = logger;
    }

    /// <summary>
    /// Get all accessible tasks (scoped to role/org)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<TaskListResponseDto>> GetTasks([FromQuery] TaskFilterDto filter)
    {
        if (!ValidateUserContext(out var userId, out var role, out var orgId))
        {
            return Unauthorized();
        }

        var result = await _taskService.GetTasksAsync(filter, userId, role, orgId);
        return Ok(result);
    }

    /// <summary>
    /// Get a specific task by ID
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TaskDto>> GetTask(int id)
    {
        if (!ValidateUserContext(out var userId, out _, out _))
        {
            return Unauthorized();
        }

        var task = await _taskService.GetByIdAsync(id, userId);
        if (task == null)
        {
            return NotFound(new { message = "Task not found or access denied" });
        }

        return Ok(task);
    }

    /// <summary>
    /// Create a new task (requires TaskCreate permission)
    /// </summary>
    [HttpPost]
    [RequirePermission(Permission.TaskCreate)]
    public async Task<ActionResult<TaskDto>> CreateTask([FromBody] TaskCreateDto dto)
    {
        if (!ValidateUserContext(out var userId, out _, out var orgId))
        {
            return Unauthorized();
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var task = await _taskService.CreateAsync(dto, userId, orgId);
        return CreatedAtAction(nameof(GetTask), new { id = task.Id }, task);
    }

    /// <summary>
    /// Update an existing task (if permitted)
    /// </summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<TaskDto>> UpdateTask(int id, [FromBody] TaskUpdateDto dto)
    {
        if (!ValidateUserContext(out var userId, out var role, out _))
        {
            return Unauthorized();
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var task = await _taskService.UpdateAsync(id, dto, userId, role);
        if (task == null)
        {
            return NotFound(new { message = "Task not found or access denied" });
        }

        return Ok(task);
    }

    /// <summary>
    /// Update task status only
    /// </summary>
    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult> UpdateTaskStatus(int id, [FromBody] TaskStatusUpdateDto dto)
    {
        if (!ValidateUserContext(out var userId, out var role, out _))
        {
            return Unauthorized();
        }

        var result = await _taskService.UpdateStatusAsync(id, dto, userId, role);
        if (!result)
        {
            return NotFound(new { message = "Task not found or access denied" });
        }

        return NoContent();
    }

    /// <summary>
    /// Delete a task (if permitted)
    /// </summary>
    [HttpDelete("{id:int}")]
    public async Task<ActionResult> DeleteTask(int id)
    {
        if (!ValidateUserContext(out var userId, out var role, out _))
        {
            return Unauthorized();
        }

        var result = await _taskService.DeleteAsync(id, userId, role);
        if (!result)
        {
            return NotFound(new { message = "Task not found or access denied" });
        }

        return NoContent();
    }

    /// <summary>
    /// Reorder tasks (for drag-and-drop)
    /// </summary>
    [HttpPost("reorder")]
    public async Task<ActionResult> ReorderTasks([FromBody] TaskBulkReorderDto dto)
    {
        if (!ValidateUserContext(out var userId, out var role, out var orgId))
        {
            return Unauthorized();
        }

        var result = await _taskService.ReorderTasksAsync(dto, userId, role, orgId);
        if (!result)
        {
            return BadRequest(new { message = "Failed to reorder tasks" });
        }

        return NoContent();
    }

    /// <summary>
    /// Get task statistics
    /// </summary>
    [HttpGet("stats")]
    public async Task<ActionResult<TaskStatsDto>> GetStats()
    {
        if (!ValidateUserContext(out var userId, out var role, out var orgId))
        {
            return Unauthorized();
        }

        var stats = await _taskService.GetStatsAsync(userId, role, orgId);
        return Ok(stats);
    }

    /// <summary>
    /// Get users that can be assigned tasks
    /// </summary>
    [HttpGet("assignable-users")]
    public async Task<ActionResult<List<UserDto>>> GetAssignableUsers()
    {
        if (!ValidateUserContext(out _, out _, out var orgId))
        {
            return Unauthorized();
        }

        var users = await _taskService.GetAssignableUsersAsync(orgId);
        var dtos = users.Select(u => u.ToDto()).ToList();
        return Ok(dtos);
    }

    private bool ValidateUserContext(out int userId, out Role role, out int organizationId)
    {
        userId = _currentUserService.UserId ?? 0;
        role = _currentUserService.Role ?? Role.Viewer;
        organizationId = _currentUserService.OrganizationId ?? 0;

        return _currentUserService.IsAuthenticated &&
               _currentUserService.UserId.HasValue &&
               _currentUserService.OrganizationId.HasValue;
    }
}
