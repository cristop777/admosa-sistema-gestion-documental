
using System.Security.Cryptography;
using Admosa.Application.Files;
using Admosa.Application.Users;
using Admosa.Domain.Entities;
using Admosa.Domain.Enums;
using Admosa.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Admosa.Infrastructure.Files;

public class FileService : IFileService
{
    private const long MaxFileSize = 20 * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf",
            ".docx",
            ".xlsx",
            ".csv",
            ".txt",
            ".jpg",
            ".jpeg",
            ".png"
        };

    private readonly ApplicationDbContext _context;
    private readonly IFileStorageService _storage;
    private readonly IFileAccessService _fileAccess;
    private readonly AuditLogService _audit;

    public FileService(
        ApplicationDbContext context,
        IFileStorageService storage,
        IFileAccessService fileAccess,
        AuditLogService audit)
    {
        _context = context;
        _storage = storage;
        _fileAccess = fileAccess;
        _audit = audit;
    }

    public async Task<Guid> UploadAsync(
        Guid userId,
        string originalName,
        string contentType,
        Stream fileStream,
        long sizeBytes,
        string sourceIp,
        CancellationToken cancellationToken = default)
    {
        if (fileStream is null || !fileStream.CanRead)
            throw new ArgumentException(
                "El flujo del archivo no es válido.",
                nameof(fileStream));

        if (sizeBytes <= 0 || sizeBytes > MaxFileSize)
            throw new InvalidOperationException(
                "El archivo debe tener un tamaño mayor que cero y un máximo de 20 MB.");

        if (string.IsNullOrWhiteSpace(originalName))
            throw new InvalidOperationException(
                "El nombre del archivo no es válido.");

        var normalizedName = originalName.Replace('\\', '/');
        var safeFileName = Path.GetFileName(normalizedName).Trim();

        if (string.IsNullOrWhiteSpace(safeFileName) ||
            safeFileName.Length > 255 ||
            safeFileName.Any(char.IsControl))
        {
            throw new InvalidOperationException(
                "El nombre del archivo no es válido.");
        }

        var extension = Path.GetExtension(safeFileName);

        if (!AllowedExtensions.Contains(extension))
            throw new InvalidOperationException(
                "El tipo de archivo no está permitido.");

        var user = await _context.Users
            .FirstOrDefaultAsync(
                u => u.Id == userId && u.IsActive,
                cancellationToken);

        if (user is null)
            throw new UnauthorizedAccessException(
                "El usuario no existe o está desactivado.");

        await using var memoryStream = new MemoryStream();

        var buffer = new byte[81920];
        long totalBytes = 0;

        while (true)
        {
            var bytesRead = await fileStream.ReadAsync(
                buffer.AsMemory(0, buffer.Length),
                cancellationToken);

            if (bytesRead == 0)
                break;

            totalBytes += bytesRead;

            if (totalBytes > MaxFileSize)
                throw new InvalidOperationException(
                    "El archivo supera el límite de 20 MB.");

            await memoryStream.WriteAsync(
                buffer.AsMemory(0, bytesRead),
                cancellationToken);
        }

        if (totalBytes == 0 || totalBytes != sizeBytes)
            throw new InvalidOperationException(
                "El tamaño del archivo no coincide con el recibido.");

        var fileContent = memoryStream.ToArray();

        if (!FileContentValidator.IsValid(extension, fileContent))
        {
            throw new InvalidOperationException(
                "El contenido del archivo no corresponde con su extensión o no es válido.");
        }

        var checksum = Convert.ToHexString(
            SHA256.HashData(fileContent));

        var validatedContentType = GetContentType(extension);

        memoryStream.Position = 0;

        var storageKey = await _storage.SaveAsync(
            memoryStream,
            safeFileName,
            cancellationToken);

        try
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var storedFile = new StoredFile
            {
                Id = Guid.NewGuid(),
                OwnerUserId = user.Id,
                AreaId = user.AreaId,
                OwnerNameSnapshot = user.FullName,
                OriginalName = safeFileName,
                StorageKey = storageKey,
                ContentType = validatedContentType,
                SizeBytes = totalBytes,
                ChecksumSha256 = checksum,
                IsDeleted = false,
                UploadedAt = DateTime.UtcNow
            };

            _context.StoredFiles.Add(storedFile);

            await _audit.RegisterAsync(
                user.Id,
                user.FullName,
                AuditAction.FileUploaded,
                sourceIp,
                storedFile.Id,
                storedFile.OriginalName,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return storedFile.Id;
        }
        catch
        {
            try
            {
                await _storage.DeleteAsync(
                    storageKey,
                    CancellationToken.None);
            }
            catch
            {
                // Se conserva la excepción original.
            }

            throw;
        }
    }

    public async Task<StoredFileDownload?> DownloadAsync(
        Guid userId,
        Guid fileId,
        string sourceIp,
        CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                u => u.Id == userId && u.IsActive,
                cancellationToken);

        if (user is null)
            throw new UnauthorizedAccessException(
                "El usuario no existe o está desactivado.");

        var hasAccess = await _fileAccess.CanAccessFileAsync(
            userId,
            fileId,
            cancellationToken);

        if (!hasAccess)
        {
            var fileName = await _context.StoredFiles
                .AsNoTracking()
                .Where(f => f.Id == fileId)
                .Select(f => f.OriginalName)
                .FirstOrDefaultAsync(cancellationToken);

            await _audit.RegisterAsync(
                user.Id,
                user.FullName,
                AuditAction.AccessDenied,
                sourceIp,
                fileName is null ? null : fileId,
                fileName,
                cancellationToken);

            return null;
        }

        var file = await _context.StoredFiles
            .AsNoTracking()
            .FirstOrDefaultAsync(
                f => f.Id == fileId && !f.IsDeleted,
                cancellationToken);

        if (file is null)
            return null;

        var content = await _storage.GetAsync(
            file.StorageKey,
            cancellationToken);

        if (content is null)
            return null;

        try
        {
            await _audit.RegisterAsync(
                user.Id,
                user.FullName,
                AuditAction.FileDownloaded,
                sourceIp,
                file.Id,
                file.OriginalName,
                cancellationToken);
        }
        catch
        {
            await content.DisposeAsync();
            throw;
        }

        return new StoredFileDownload
        {
            Id = file.Id,
            OriginalName = file.OriginalName,
            ContentType = file.ContentType,
            SizeBytes = file.SizeBytes,
            Content = content
        };
    }

    public async Task<bool> DeleteAsync(
        Guid userId,
        Guid fileId,
        string sourceIp,
        CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(
                u => u.Id == userId && u.IsActive,
                cancellationToken);

        if (user is null)
            throw new UnauthorizedAccessException(
                "El usuario no existe o está desactivado.");

        // La eliminación utiliza una autorización independiente
        // de la consulta y descarga.
        var hasAccess = await _fileAccess.CanDeleteFileAsync(
            userId,
            fileId,
            cancellationToken);

        if (!hasAccess)
        {
            var fileName = await _context.StoredFiles
                .AsNoTracking()
                .Where(f => f.Id == fileId)
                .Select(f => f.OriginalName)
                .FirstOrDefaultAsync(cancellationToken);

            await _audit.RegisterAsync(
                user.Id,
                user.FullName,
                AuditAction.AccessDenied,
                sourceIp,
                fileName is null ? null : fileId,
                fileName,
                cancellationToken);

            return false;
        }

        var file = await _context.StoredFiles
            .FirstOrDefaultAsync(
                f => f.Id == fileId && !f.IsDeleted,
                cancellationToken);

        if (file is null)
            return false;

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        file.IsDeleted = true;
        file.DeletedByUserId = user.Id;
        file.DeletedByNameSnapshot = user.FullName;
        file.DeletedAt = DateTime.UtcNow;

        await _audit.RegisterAsync(
            user.Id,
            user.FullName,
            AuditAction.FileDeleted,
            sourceIp,
            file.Id,
            file.OriginalName,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    public async Task<PagedFileResult> GetPagedAsync(
        Guid userId,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);

        page = Math.Clamp(
            page,
            1,
            (int.MaxValue / pageSize) + 1);

        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId && u.IsActive)
            .Select(u => new
            {
                u.Id,
                u.AreaId
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
            throw new UnauthorizedAccessException(
                "El usuario no existe o está desactivado.");

        var role = await (
            from userRole in _context.UserRoles
            join applicationRole in _context.Roles
                on userRole.RoleId equals applicationRole.Id
            where userRole.UserId == userId
            select applicationRole.Name
        ).FirstOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(role))
            throw new UnauthorizedAccessException(
                "El usuario no tiene un rol válido.");

        var files = _context.StoredFiles
            .AsNoTracking()
            .Where(f => !f.IsDeleted);

        if (role == UserRoleRules.StandardUser)
        {
            files = files.Where(f => f.OwnerUserId == userId);
        }
        else if (role == UserRoleRules.AreaHead)
        {
            if (user.AreaId is null)
            {
                files = files.Where(f => f.OwnerUserId == userId);
            }
            else
            {
                var areaId = user.AreaId.Value;

                files = files.Where(f =>
                    f.OwnerUserId == userId ||
                    (
                        f.AreaId == areaId &&
                        f.OwnerUserId != null &&
                        _context.UserRoles.Any(ur =>
                            ur.UserId == f.OwnerUserId &&
                            _context.Roles.Any(r =>
                                r.Id == ur.RoleId &&
                                r.Name == UserRoleRules.StandardUser))
                    ));
            }
        }
        else if (role == UserRoleRules.Manager)
        {
            files = files.Where(f =>
                f.OwnerUserId == userId ||
                (
                    f.AreaId != null &&
                    _context.UserManagedAreas.Any(assignment =>
                        assignment.UserId == userId &&
                        assignment.AreaId == f.AreaId)
                ));
        }
        else if (role != UserRoleRules.Admin)
        {
            throw new UnauthorizedAccessException(
                "El rol no tiene permisos para consultar archivos.");
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim();

            files = files.Where(f =>
                EF.Functions.ILike(
                    f.OriginalName,
                    $"%{searchTerm}%"));
        }

        var totalItems = await files.CountAsync(cancellationToken);

        var items = await files
            .OrderByDescending(f => f.UploadedAt)
            .ThenBy(f => f.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new FileListItem
            {
                Id = f.Id,
                OriginalName = f.OriginalName,
                ContentType = f.ContentType,
                SizeBytes = f.SizeBytes,
                OwnerName = f.OwnerNameSnapshot,
                UploadedAt = f.UploadedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedFileResult
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems
        };
    }

    private static string GetContentType(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",

            ".docx" =>
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",

            ".xlsx" =>
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",

            ".csv" => "text/csv",

            ".txt" => "text/plain",

            ".jpg" or ".jpeg" => "image/jpeg",

            ".png" => "image/png",

            _ => "application/octet-stream"
        };
    }
}
