using Microsoft.EntityFrameworkCore;
using todoRefresher.Data;
using todoRefresher.Models.DTOs;
using todoRefresher.Models.Entities;

namespace todoRefresher.Services;

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AuditService> _logger;

    public AuditService(ApplicationDbContext context, ILogger<AuditService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task LogAsync(int userId, string action, string entityType, int? entityId = null,
        string? details = null, string? ipAddress = null, string? userAgent = null,
        bool success = true, string? errorMessage = null)
    {
        try
        {
            var auditLog = new AuditLog
            {
                UserId = userId,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Details = details,
                IpAddress = ipAddress,
                UserAgent = userAgent?.Length > 500 ? userAgent[..500] : userAgent,
                Timestamp = DateTime.UtcNow,
                Success = success,
                ErrorMessage = errorMessage
            };

            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            // Also log to console/file
            var logLevel = success ? LogLevel.Information : LogLevel.Warning;
            _logger.Log(logLevel,
                "AUDIT: User {UserId} - {Action} on {EntityType}:{EntityId} - Success: {Success} - {Details}",
                userId, action, entityType, entityId, success, details);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write audit log for user {UserId}, action {Action}", userId, action);
        }
    }

    public async Task<AuditLogListResponseDto> GetLogsAsync(AuditLogFilterDto filter, int requestingUserId)
    {
        var query = _context.AuditLogs
            .Include(a => a.User)
            .AsQueryable();

        // Apply filters
        if (filter.UserId.HasValue)
        {
            query = query.Where(a => a.UserId == filter.UserId.Value);
        }

        if (!string.IsNullOrEmpty(filter.Action))
        {
            query = query.Where(a => a.Action == filter.Action);
        }

        if (!string.IsNullOrEmpty(filter.EntityType))
        {
            query = query.Where(a => a.EntityType == filter.EntityType);
        }

        if (filter.FromDate.HasValue)
        {
            query = query.Where(a => a.Timestamp >= filter.FromDate.Value);
        }

        if (filter.ToDate.HasValue)
        {
            query = query.Where(a => a.Timestamp <= filter.ToDate.Value);
        }

        if (filter.SuccessOnly.HasValue)
        {
            query = query.Where(a => a.Success == filter.SuccessOnly.Value);
        }

        var totalCount = await query.CountAsync();

        var logs = await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(a => a.ToDto())
            .ToListAsync();

        return new AuditLogListResponseDto
        {
            Logs = logs,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<List<AuditLogDto>> GetRecentLogsForUserAsync(int userId, int count = 10)
    {
        return await _context.AuditLogs
            .Include(a => a.User)
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.Timestamp)
            .Take(count)
            .Select(a => a.ToDto())
            .ToListAsync();
    }

    public async Task<List<AuditLogDto>> GetLogsForEntityAsync(string entityType, int entityId)
    {
        return await _context.AuditLogs
            .Include(a => a.User)
            .Where(a => a.EntityType == entityType && a.EntityId == entityId)
            .OrderByDescending(a => a.Timestamp)
            .Select(a => a.ToDto())
            .ToListAsync();
    }
}
