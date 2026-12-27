
using Admosa.Api.Services;
using System.Security.Claims;
using Admosa.Application.Files;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Admosa.Api.Controllers;

[ApiController]
[Route("api/files")]
[Authorize]
public class FilesController : ControllerBase
{
    private const long MaxFileSize = 20 * 1024 * 1024;

    private readonly IFileService _fileService;

    public FilesController(IFileService fileService)
    {
        _fileService = fileService;
    }

    // ==========================================
    // 1. Cargar archivo
    // ==========================================

    [HttpPost("upload")]
    [RequestSizeLimit(21 * 1024 * 1024)]
    [RequestFormLimits(
        MultipartBodyLengthLimit = 21 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        [FromForm] IFormFile file,
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();

        if (userId is null)
            return Unauthorized();

        if (file is null || file.Length == 0)
            return BadRequest("Debe seleccionar un archivo válido.");

        if (file.Length > MaxFileSize)
            return BadRequest("El tamaño máximo permitido es 20 MB.");

        try
        {
            await using var stream = file.OpenReadStream();

            var fileId = await _fileService.UploadAsync(
                userId.Value,
                file.FileName,
                file.ContentType,
                stream,
                file.Length,
                GetSourceIp(),
                cancellationToken);

            return CreatedAtAction(
                nameof(Download),
                new { fileId },
                new
                {
                    Message = "Archivo cargado correctamente.",
                    FileId = fileId,
                    FileName = Path.GetFileName(file.FileName),
                    SizeBytes = file.Length
                });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new
            {
                Message = exception.Message
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
    }

    // ==========================================
    // 2. Descargar archivo
    // ==========================================

    [HttpGet("{fileId:guid}/download")]
    public async Task<IActionResult> Download(
        Guid fileId,
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();

        if (userId is null)
            return Unauthorized();

        try
        {
            var file = await _fileService.DownloadAsync(
                userId.Value,
                fileId,
                GetSourceIp(),
                cancellationToken);

            if (file is null)
                return NotFound(
                    "Archivo no encontrado o acceso denegado.");

            return File(
                file.Content,
                file.ContentType,
                file.OriginalName);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
    }

    // ==========================================
    // 3. Eliminar archivo (borrado lógico)
    // ==========================================

    [HttpDelete("{fileId:guid}")]
    public async Task<IActionResult> Delete(
        Guid fileId,
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();

        if (userId is null)
            return Unauthorized();

        try
        {
            var deleted = await _fileService.DeleteAsync(
                userId.Value,
                fileId,
                GetSourceIp(),
                cancellationToken);

            if (!deleted)
                return NotFound(
                    "Archivo no encontrado o acceso denegado.");

            return Ok(new
            {
                Message = "Archivo eliminado correctamente."
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
    }

    // ==========================================
    // 4. Listar archivos con búsqueda y paginación
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> GetFiles(
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var userId = GetAuthenticatedUserId();

        if (userId is null)
            return Unauthorized();

        try
        {
            var result = await _fileService.GetPagedAsync(
                userId.Value,
                search,
                page,
                pageSize,
                cancellationToken);

            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
    }

    // ==========================================
    // 5. Métodos auxiliares
    // ==========================================

    private Guid? GetAuthenticatedUserId()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (Guid.TryParse(userId, out var parsedId))
            return parsedId;

        return null;
    }

    private string GetSourceIp()
    {
        return ClientIpAddressResolver.GetAuditClientIp(HttpContext)
            ?? "Unknown";
    }
}
