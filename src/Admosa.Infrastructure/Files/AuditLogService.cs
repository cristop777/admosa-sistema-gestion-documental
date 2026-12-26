
using Admosa.Domain.Entities;
using Admosa.Domain.Enums;
using Admosa.Infrastructure.Persistence;

namespace Admosa.Infrastructure.Files;

public class AuditLogService
{
    private readonly ApplicationDbContext _context;

    public AuditLogService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task RegisterAsync(
        Guid? actorUserId,
        string actorName,
        AuditAction action,
        string? sourceIp = null,
        Guid? fileId = null,
        string? fileName = null,
        CancellationToken cancellationToken = default)
    {
        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = actorUserId,
            ActorNameSnapshot = actorName,
            Action = action,
            SourceIp = sourceIp,
            FileId = fileId,
            FileNameSnapshot = fileName,
            OccurredAt = DateTime.UtcNow
        };

        _context.AuditLogs.Add(auditLog);

        await _context.SaveChangesAsync(cancellationToken);
    }
}
