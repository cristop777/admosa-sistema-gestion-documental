using Admosa.Domain.Enums;

namespace Admosa.Domain.Entities;

public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? ActorUserId { get; set; }

    public Guid? FileId { get; set; }

    public string ActorNameSnapshot { get; set; } = string.Empty;

    public string? FileNameSnapshot { get; set; }

    public AuditAction Action { get; set; }

    public string? SourceIp { get; set; }

    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}