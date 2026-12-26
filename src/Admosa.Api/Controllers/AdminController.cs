
using Admosa.Application.Users;
using Admosa.Domain.Entities;
using Admosa.Infrastructure.Identity;
using Admosa.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Admosa.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = UserRoleRules.Admin)]
public class AdminController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // =========================
    // USUARIOS
    // =========================

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(
        CancellationToken cancellationToken)
    {
        var users = await _userManager.Users
            .AsNoTracking()
            .OrderBy(x => x.Email)
            .ToListAsync(cancellationToken);

        var result = new List<object>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);

            var areaName = user.AreaId.HasValue
                ? await _db.Areas
                    .Where(x => x.Id == user.AreaId.Value)
                    .Select(x => x.Name)
                    .FirstOrDefaultAsync(cancellationToken)
                : null;

            result.Add(new
            {
                user.Id,
                user.FullName,
                user.Email,
                user.IsActive,
                user.AreaId,
                AreaName = areaName,
                Role = roles.FirstOrDefault()
            });
        }

        return Ok(result);
    }

    [HttpPost("users")]
    public async Task<IActionResult> CreateUser(
        CreateUserRequest request)
    {
        if (!UserRoleRules.IsValidRole(request.Role))
            return BadRequest("El rol indicado no es válido.");

        if (string.IsNullOrWhiteSpace(request.FullName) ||
            string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password))
            return BadRequest("Todos los campos obligatorios deben completarse.");

        var areaError = await ValidateUserAreas(
            request.Role,
            request.AreaId,
            request.ManagedAreaIds);

        if (areaError != null)
            return BadRequest(areaError);

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim(),
            UserName = request.Email.Trim(),
            AreaId = UserRoleRules.RequiresArea(request.Role)
                ? request.AreaId
                : null,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(
            user,
            request.Password);

        if (!createResult.Succeeded)
            return BadRequest(createResult.Errors);

        var roleResult = await _userManager.AddToRoleAsync(
            user,
            request.Role);

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return BadRequest(roleResult.Errors);
        }

        if (request.Role == UserRoleRules.Manager)
            await SaveManagedAreas(user.Id, request.ManagedAreaIds);

        return CreatedAtAction(
            nameof(GetUsers),
            new { },
            new { user.Id, user.FullName, user.Email, request.Role });
    }

    [HttpPut("users/{userId:guid}")]
    public async Task<IActionResult> UpdateUser(
        Guid userId,
        UpdateUserRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user == null)
            return NotFound("Usuario no encontrado.");

        var currentUserId = _userManager.GetUserId(User);

        var currentRoles = await _userManager.GetRolesAsync(user);
        var currentRole = currentRoles.FirstOrDefault();

        if (userId.ToString() == currentUserId &&
            currentRole != request.Role)
            return BadRequest("No puedes cambiar tu propio rol.");

        if (!UserRoleRules.IsValidRole(request.Role))
            return BadRequest("El rol indicado no es válido.");

        var areaError = await ValidateUserAreas(
            request.Role,
            request.AreaId,
            request.ManagedAreaIds);

        if (areaError != null)
            return BadRequest(areaError);

        if (string.IsNullOrWhiteSpace(request.FullName) ||
            string.IsNullOrWhiteSpace(request.Email))
            return BadRequest("Nombre y correo son obligatorios.");

        user.FullName = request.FullName.Trim();
        user.AreaId = UserRoleRules.RequiresArea(request.Role)
            ? request.AreaId
            : null;
        user.UpdatedAt = DateTime.UtcNow;

        var emailResult = await _userManager.SetEmailAsync(
            user,
            request.Email.Trim());

        if (!emailResult.Succeeded)
            return BadRequest(emailResult.Errors);

        var usernameResult = await _userManager.SetUserNameAsync(
            user,
            request.Email.Trim());

        if (!usernameResult.Succeeded)
            return BadRequest(usernameResult.Errors);

        var updateResult = await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
            return BadRequest(updateResult.Errors);

        if (currentRole != request.Role)
        {
            if (currentRoles.Count > 0)
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(
                    user,
                    currentRoles);

                if (!removeResult.Succeeded)
                    return BadRequest(removeResult.Errors);
            }

            var addResult = await _userManager.AddToRoleAsync(
                user,
                request.Role);

            if (!addResult.Succeeded)
                return BadRequest(addResult.Errors);
        }

        if (currentRole == UserRoleRules.Manager ||
            request.Role == UserRoleRules.Manager)
        {
            await SaveManagedAreas(
                user.Id,
                request.Role == UserRoleRules.Manager
                    ? request.ManagedAreaIds
                    : []);
        }

        return Ok(new
        {
            user.Id,
            user.FullName,
            user.Email,
            Role = request.Role
        });
    }

    [HttpPatch("users/{userId:guid}/status")]
    public async Task<IActionResult> ChangeUserStatus(
        Guid userId,
        ChangeUserStatusRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user == null)
            return NotFound("Usuario no encontrado.");

        if (userId.ToString() == _userManager.GetUserId(User))
            return BadRequest("No puedes desactivar tu propia cuenta.");

        user.IsActive = request.IsActive;
        user.UpdatedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
            return BadRequest(result.Errors);

        return Ok(new
        {
            user.Id,
            user.IsActive
        });
    }

    // =========================
    // ÁREAS
    // =========================

    [HttpGet("areas")]
    public async Task<IActionResult> GetAreas(
        CancellationToken cancellationToken)
    {
        var areas = await _db.Areas
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.Description,
                x.IsActive,
                x.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(areas);
    }

    [HttpPost("areas")]
    public async Task<IActionResult> CreateArea(
        AreaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest("El nombre del área es obligatorio.");

        var name = request.Name.Trim();

        if (await _db.Areas.AnyAsync(x => x.Name == name))
            return Conflict("Ya existe un área con ese nombre.");

        var area = new Area
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = request.Description?.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _db.Areas.Add(area);
        await _db.SaveChangesAsync();

        return Ok(area);
    }

    [HttpPut("areas/{areaId:guid}")]
    public async Task<IActionResult> UpdateArea(
        Guid areaId,
        AreaRequest request)
    {
        var area = await _db.Areas.FindAsync(areaId);

        if (area == null)
            return NotFound("Área no encontrada.");

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest("El nombre del área es obligatorio.");

        var name = request.Name.Trim();

        if (await _db.Areas.AnyAsync(
            x => x.Id != areaId && x.Name == name))
            return Conflict("Ya existe un área con ese nombre.");

        area.Name = name;
        area.Description = request.Description?.Trim();

        await _db.SaveChangesAsync();

        return Ok(area);
    }

    // =========================
    // VALIDACIONES Y ASIGNACIONES
    // =========================

    private async Task<string?> ValidateUserAreas(
        string role,
        Guid? areaId,
        List<Guid>? managedAreaIds)
    {
        if (UserRoleRules.RequiresArea(role))
        {
            if (!areaId.HasValue)
                return "Este rol requiere un área.";

            var validArea = await _db.Areas.AnyAsync(
                x => x.Id == areaId.Value && x.IsActive);

            if (!validArea)
                return "El área indicada no existe o está inactiva.";
        }

        if (role == UserRoleRules.Manager)
        {
            if (managedAreaIds == null || managedAreaIds.Count == 0)
                return "El gerente debe tener al menos un área asignada.";

            var ids = managedAreaIds.Distinct().ToList();

            var validCount = await _db.Areas.CountAsync(
                x => ids.Contains(x.Id) && x.IsActive);

            if (validCount != ids.Count)
                return "Una o más áreas no existen o están inactivas.";
        }

        return null;
    }

    private async Task SaveManagedAreas(
        Guid userId,
        List<Guid>? areaIds)
    {
        var existing = await _db.UserManagedAreas
            .Where(x => x.UserId == userId)
            .ToListAsync();

        _db.UserManagedAreas.RemoveRange(existing);

        foreach (var areaId in (areaIds ?? []).Distinct())
        {
            _db.UserManagedAreas.Add(new UserManagedArea
            {
                UserId = userId,
                AreaId = areaId,
                AssignedAt = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();
    }
}

// =========================
// REQUESTS
// =========================

public record CreateUserRequest(
    string FullName,
    string Email,
    string Password,
    string Role,
    Guid? AreaId,
    List<Guid>? ManagedAreaIds);

public record UpdateUserRequest(
    string FullName,
    string Email,
    string Role,
    Guid? AreaId,
    List<Guid>? ManagedAreaIds);

public record ChangeUserStatusRequest(bool IsActive);

public record AreaRequest(
    string Name,
    string? Description);
