using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using STI_VoterSystem.Data;
using STI_VoterSystem.Models;

namespace STI_VoterSystem.Services;

public interface IAuditService
{
    Task RecordAsync(
        string action,
        string? entityType = null,
        string? entityId = null,
        string? details = null,
        int? actorUserId = null,
        string? actorName = null);
}

/// <summary>
/// Persists administrative audit entries. Failures are swallowed so auditing can
/// never break the primary operation, but they are logged for diagnostics.
/// </summary>
public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<AuditService> _logger;

    public AuditService(
        ApplicationDbContext context,
        IHttpContextAccessor httpContextAccessor,
        ILogger<AuditService> logger)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public async Task RecordAsync(
        string action,
        string? entityType = null,
        string? entityId = null,
        string? details = null,
        int? actorUserId = null,
        string? actorName = null)
    {
        try
        {
            var http = _httpContextAccessor.HttpContext;
            var user = http?.User;

            var contextUserId = int.TryParse(user?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : (int?)null;

            _context.AuditLogs.Add(new AuditLog
            {
                Action = Truncate(action, 100) ?? string.Empty,
                EntityType = Truncate(entityType, 100),
                EntityId = Truncate(entityId, 100),
                Details = Truncate(details, 1000),
                ActorUserId = actorUserId ?? contextUserId,
                ActorName = Truncate(actorName ?? user?.FindFirstValue(ClaimTypes.Name), 150),
                IpAddress = Truncate(http?.Connection.RemoteIpAddress?.ToString(), 60),
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to write audit entry for action {Action}.", action);
        }
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
