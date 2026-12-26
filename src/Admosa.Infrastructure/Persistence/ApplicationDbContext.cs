
using Admosa.Domain.Entities;
using Admosa.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Admosa.Infrastructure.Persistence;

public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Area> Areas => Set<Area>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<UserManagedArea> UserManagedAreas => Set<UserManagedArea>();

    // Protección de auditoría para todas las variantes de SaveChanges.

    public override int SaveChanges()
    {
        ValidateAuditLogs();
        return base.SaveChanges();
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ValidateAuditLogs();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        ValidateAuditLogs();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ValidateAuditLogs();

        return base.SaveChangesAsync(
            acceptAllChangesOnSuccess,
            cancellationToken);
    }

    private void ValidateAuditLogs()
    {
        var invalidEntries = ChangeTracker
            .Entries<AuditLog>()
            .Where(entry =>
                entry.State == EntityState.Modified ||
                entry.State == EntityState.Deleted)
            .ToList();

        if (invalidEntries.Count > 0)
        {
            throw new InvalidOperationException(
                "Los registros de auditoría son inmutables. " +
                "No se permite modificarlos ni eliminarlos.");
        }
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        ConfigureAreas(builder);
        ConfigureUsers(builder);
        ConfigureStoredFiles(builder);
        ConfigureAuditLogs(builder);
        ConfigureUserManagedAreas(builder);
    }

    private static void ConfigureAreas(ModelBuilder builder)
    {
        builder.Entity<Area>(entity =>
        {
            entity.ToTable("Areas");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.Description)
                .HasMaxLength(500);

            entity.Property(x => x.IsActive)
                .IsRequired();

            entity.Property(x => x.CreatedAt)
                .IsRequired();

            entity.HasIndex(x => x.Name)
                .IsUnique();
        });
    }

    private static void ConfigureUsers(ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(x => x.FullName)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(x => x.IsActive)
                .IsRequired();

            entity.Property(x => x.CreatedAt)
                .IsRequired();

            entity.HasOne<Area>()
                .WithMany()
                .HasForeignKey(x => x.AreaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.AreaId);
        });

        // Cada usuario puede tener como máximo un rol.
        builder.Entity<IdentityUserRole<Guid>>()
            .HasIndex(x => x.UserId)
            .IsUnique();
    }

    private static void ConfigureStoredFiles(ModelBuilder builder)
    {
        builder.Entity<StoredFile>(entity =>
        {
            entity.ToTable("StoredFiles");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.OriginalName)
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(x => x.StorageKey)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(x => x.ContentType)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.ChecksumSha256)
                .HasMaxLength(64)
                .IsRequired();

            entity.Property(x => x.OwnerNameSnapshot)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(x => x.DeletedByNameSnapshot)
                .HasMaxLength(256);

            entity.HasIndex(x => x.StorageKey)
                .IsUnique();

            entity.HasIndex(x => new { x.AreaId, x.UploadedAt });
            entity.HasIndex(x => new { x.OwnerUserId, x.UploadedAt });

            entity.HasOne<Area>()
                .WithMany()
                .HasForeignKey(x => x.AreaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(x => x.OwnerUserId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(x => x.DeletedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureAuditLogs(ModelBuilder builder)
    {
        builder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.ActorNameSnapshot)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(x => x.FileNameSnapshot)
                .HasMaxLength(255);

            entity.Property(x => x.SourceIp)
                .HasMaxLength(45);

            entity.Property(x => x.Action)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(x => x.OccurredAt);
            entity.HasIndex(x => x.Action);
            entity.HasIndex(x => new { x.ActorUserId, x.OccurredAt });
            entity.HasIndex(x => x.FileId);

            // ActorUserId y FileId son referencias históricas.
            // No deben tener claves foráneas hacia usuarios o archivos.
            // Así se conserva el historial aunque se eliminen físicamente
            // los registros relacionados.
        });
    }

    private static void ConfigureUserManagedAreas(ModelBuilder builder)
    {
        builder.Entity<UserManagedArea>(entity =>
        {
            entity.ToTable("UserManagedAreas");

            entity.HasKey(x => new { x.UserId, x.AreaId });

            entity.Property(x => x.AssignedAt)
                .IsRequired();

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<Area>()
                .WithMany()
                .HasForeignKey(x => x.AreaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.AreaId);
        });
    }
}
