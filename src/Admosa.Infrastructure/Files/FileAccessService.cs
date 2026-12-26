
using Admosa.Application.Files;
using Admosa.Application.Users;
using Admosa.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Admosa.Infrastructure.Files;

public class FileAccessService : IFileAccessService
{
    private readonly ApplicationDbContext _context;

    public FileAccessService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> CanAccessFileAsync(
        Guid userId,
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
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
            return false;

        var role = await GetUserRoleAsync(userId, cancellationToken);

        if (string.IsNullOrWhiteSpace(role))
            return false;

        var file = await _context.StoredFiles
            .AsNoTracking()
            .Where(f => f.Id == fileId && !f.IsDeleted)
            .Select(f => new
            {
                f.OwnerUserId,
                f.AreaId
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (file is null)
            return false;

        // Administrador: acceso a todos los archivos.
        if (role == UserRoleRules.Admin)
            return true;

        // Usuario estándar: solamente sus archivos.
        if (role == UserRoleRules.StandardUser)
            return file.OwnerUserId == userId;

        // Jefe de área: propios y archivos de usuarios estándar de su área.
        if (role == UserRoleRules.AreaHead)
        {
            if (file.OwnerUserId == userId)
                return true;

            if (user.AreaId is null || file.AreaId != user.AreaId)
                return false;

            if (file.OwnerUserId is null)
                return false;

            return await _context.UserRoles
                .AnyAsync(
                    ur => ur.UserId == file.OwnerUserId &&
                          _context.Roles.Any(
                              r => r.Id == ur.RoleId &&
                                   r.Name == UserRoleRules.StandardUser),
                    cancellationToken);
        }

        // Gerente: propios y archivos de sus áreas asignadas.
        if (role == UserRoleRules.Manager)
        {
            if (file.OwnerUserId == userId)
                return true;

            if (file.AreaId is null)
                return false;

            return await _context.UserManagedAreas
                .AsNoTracking()
                .AnyAsync(
                    assignment =>
                        assignment.UserId == userId &&
                        assignment.AreaId == file.AreaId,
                    cancellationToken);
        }

        return false;
    }

    public async Task<bool> CanDeleteFileAsync(
        Guid userId,
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId && u.IsActive)
            .Select(u => new
            {
                u.Id
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
            return false;

        var role = await GetUserRoleAsync(userId, cancellationToken);

        if (string.IsNullOrWhiteSpace(role))
            return false;

        var file = await _context.StoredFiles
            .AsNoTracking()
            .Where(f => f.Id == fileId && !f.IsDeleted)
            .Select(f => new
            {
                f.OwnerUserId,
                f.AreaId
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (file is null)
            return false;

        // Administrador: puede eliminar cualquier archivo.
        if (role == UserRoleRules.Admin)
            return true;

        // StandardUser y AreaHead: únicamente archivos propios.
        if (role == UserRoleRules.StandardUser ||
            role == UserRoleRules.AreaHead)
        {
            return file.OwnerUserId == userId;
        }

        // Gerente: propios y archivos de sus áreas asignadas.
        if (role == UserRoleRules.Manager)
        {
            if (file.OwnerUserId == userId)
                return true;

            if (file.AreaId is null)
                return false;

            return await _context.UserManagedAreas
                .AsNoTracking()
                .AnyAsync(
                    assignment =>
                        assignment.UserId == userId &&
                        assignment.AreaId == file.AreaId,
                    cancellationToken);
        }

        return false;
    }

    private async Task<string?> GetUserRoleAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await (
            from userRole in _context.UserRoles
            join applicationRole in _context.Roles
                on userRole.RoleId equals applicationRole.Id
            where userRole.UserId == userId
            select applicationRole.Name
        ).FirstOrDefaultAsync(cancellationToken);
    }
}
