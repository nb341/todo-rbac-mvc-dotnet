using todoRefresher.Models.DTOs;
using todoRefresher.Models.Entities;

namespace todoRefresher.Services;

public interface IAuditService
{
    Task LogAsync(int userId, string action, string entityType, int? entityId = null,
        string? details = null, string? ipAddress = null, string? userAgent = null,
        bool success = true, string? errorMessage = null);

    Task<AuditLogListResponseDto> GetLogsAsync(AuditLogFilterDto filter, int requestingUserId);

    Task<List<AuditLogDto>> GetRecentLogsForUserAsync(int userId, int count = 10);

    Task<List<AuditLogDto>> GetLogsForEntityAsync(string entityType, int entityId);
}
