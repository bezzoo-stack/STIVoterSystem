using System.ComponentModel.DataAnnotations;

namespace STI_VoterSystem.Models;

/// <summary>
/// Append-only record of important administrative actions. Audit entries never
/// store passwords, one-time codes, or individual ballot selections.
/// </summary>
public class AuditLog
{
    [Key]
    public int AuditLogId { get; set; }

    [Required, MaxLength(100)]
    public string Action { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? EntityType { get; set; }

    [MaxLength(100)]
    public string? EntityId { get; set; }

    [MaxLength(1000)]
    public string? Details { get; set; }

    public int? ActorUserId { get; set; }

    [MaxLength(150)]
    public string? ActorName { get; set; }

    [MaxLength(60)]
    public string? IpAddress { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
