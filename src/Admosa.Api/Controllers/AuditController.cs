using Admosa.Application.Users;
using Admosa.Domain.Enums;
using Admosa.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Admosa.Api.Controllers;

[ApiController]
[Route("api/audit")]
[Authorize(Roles = $"{UserRoleRules.Admin},{UserRoleRules.Manager}")]
public class AuditController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public AuditController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAuditLogs(
        [FromQuery] string? action,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
            return BadRequest("El número de página debe ser mayor que cero.");

        if (pageSize < 1 || pageSize > 100)
            return BadRequest("El tamaño de página debe estar entre 1 y 100.");

        var query = _db.AuditLogs.AsNoTracking();

        // Administrador: puede consultar todo el historial.
        if (User.IsInRole(UserRoleRules.Admin))
        {
            // No se aplica restricción adicional.
        }
        // Gerente: historial propio y de usuarios de sus áreas.
        else if (User.IsInRole(UserRoleRules.Manager))
        {
            var userIdClaim = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(userIdClaim, out var managerId))
                return Unauthorized();

            var managedAreaIds = _db.UserManagedAreas
                .AsNoTracking()
                .Where(x => x.UserId == managerId)
                .Select(x => x.AreaId);

            var managedUserIds = _db.Users
                .AsNoTracking()
                .Where(x =>
                    x.AreaId.HasValue &&
                    managedAreaIds.Contains(x.AreaId.Value))
                .Select(x => x.Id);

            query = query.Where(x =>
                x.ActorUserId == managerId ||
                (x.ActorUserId.HasValue &&
                 managedUserIds.Contains(x.ActorUserId.Value)));
        }
        else
        {
            return Forbid();
        }

        // Filtro por acción.
        if (!string.IsNullOrWhiteSpace(action))
        {
            if (!Enum.TryParse<AuditAction>(
                    action,
                    true,
                    out var parsedAction) ||
                !Enum.IsDefined(parsedAction))
            {
                return BadRequest("El tipo de acción indicado no es válido.");
            }

            query = query.Where(x => x.Action == parsedAction);
        }

        var totalRecords = await query.CountAsync(cancellationToken);

        var records = await query
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.Id,
                x.OccurredAt,
                Action = x.Action.ToString(),
                x.ActorUserId,
                ActorName = x.ActorNameSnapshot,
                x.FileId,
                FileName = x.FileNameSnapshot,
                x.SourceIp
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            Page = page,
            PageSize = pageSize,
            TotalRecords = totalRecords,
            TotalPages = (int)Math.Ceiling(
                totalRecords / (double)pageSize),
            Records = records
        });
    }
}