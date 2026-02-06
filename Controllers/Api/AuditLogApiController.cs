using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using todoRefresher.Authorization;
using todoRefresher.Models.DTOs;
using todoRefresher.Models.Entities;
using todoRefresher.Services;

namespace todoRefresher.Controllers.Api;

[Route("api/audit-log")]
[ApiController]
[Authorize]
[RequireRole(Role.Admin)] // Only Admin and Owner can view audit logs
public class AuditLogApiController : ControllerBase
{
    private readonly IAuditService _auditService;
    private readonly ICurrentUserService _currentUserService;

    public AuditLogApiController(
        IAuditService auditService,
        ICurrentUserService currentUserService)
    {
        _auditService = auditService;
        _currentUserService = currentUserService;
    }

    /// <summary>
    /// Get audit logs with filtering (Owner/Admin only)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<AuditLogListResponseDto>> GetLogs([FromQuery] AuditLogFilterDto filter)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _auditService.GetLogsAsync(filter, _currentUserService.UserId.Value);
        return Ok(result);
    }

    /// <summary>
    /// Get recent logs for a specific user
    /// </summary>
    [HttpGet("user/{userId:int}")]
    public async Task<ActionResult<List<AuditLogDto>>> GetLogsForUser(int userId, [FromQuery] int count = 10)
    {
        var logs = await _auditService.GetRecentLogsForUserAsync(userId, count);
        return Ok(logs);
    }

    /// <summary>
    /// Get logs for a specific entity
    /// </summary>
    [HttpGet("entity/{entityType}/{entityId:int}")]
    public async Task<ActionResult<List<AuditLogDto>>> GetLogsForEntity(string entityType, int entityId)
    {
        var logs = await _auditService.GetLogsForEntityAsync(entityType, entityId);
        return Ok(logs);
    }
}
