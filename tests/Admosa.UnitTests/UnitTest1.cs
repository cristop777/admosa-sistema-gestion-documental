
using Admosa.Domain.Entities;
using Admosa.Domain.Enums;
using Admosa.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Admosa.UnitTests;

public class ApplicationDbContextAuditLogTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldAllowNewAuditLog()
    {
        using var context = CreateContext();

        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorNameSnapshot = "Usuario de prueba",
            Action = AuditAction.LoginSuccess,
            SourceIp = "127.0.0.1",
            OccurredAt = DateTime.UtcNow
        };

        context.AuditLogs.Add(auditLog);

        await context.SaveChangesAsync();

        var savedLog = await context.AuditLogs
            .SingleAsync();

        Assert.Equal("Usuario de prueba", savedLog.ActorNameSnapshot);
        Assert.Equal(AuditAction.LoginSuccess, savedLog.Action);
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldRejectAuditLogModification()
    {
        using var context = CreateContext();

        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorNameSnapshot = "Usuario original",
            Action = AuditAction.LoginSuccess,
            OccurredAt = DateTime.UtcNow
        };

        context.AuditLogs.Add(auditLog);
        await context.SaveChangesAsync();

        context.ChangeTracker.Clear();

        var existingLog = await context.AuditLogs
            .SingleAsync();

        existingLog.ActorNameSnapshot = "Usuario modificado";

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.SaveChangesAsync());

        context.ChangeTracker.Clear();

        var persistedLog = await context.AuditLogs.SingleAsync();

        Assert.Equal("Usuario original", persistedLog.ActorNameSnapshot);
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldRejectAuditLogDeletion()
    {
        using var context = CreateContext();

        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorNameSnapshot = "Usuario original",
            Action = AuditAction.FileUploaded,
            FileNameSnapshot = "documento.txt",
            OccurredAt = DateTime.UtcNow
        };

        context.AuditLogs.Add(auditLog);
        await context.SaveChangesAsync();

        context.ChangeTracker.Clear();

        var existingLog = await context.AuditLogs
            .SingleAsync();

        context.AuditLogs.Remove(existingLog);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.SaveChangesAsync());

        context.ChangeTracker.Clear();

        var count = await context.AuditLogs.CountAsync();

        Assert.Equal(1, count);
    }

    [Fact]
    public void SaveChanges_ShouldRejectAuditLogModification()
    {
        using var context = CreateContext();

        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorNameSnapshot = "Usuario original",
            Action = AuditAction.LoginSuccess,
            OccurredAt = DateTime.UtcNow
        };

        context.AuditLogs.Add(auditLog);
        context.SaveChanges();

        auditLog.ActorNameSnapshot = "Usuario modificado";

        Assert.Throws<InvalidOperationException>(
            () => context.SaveChanges());
    }
}
