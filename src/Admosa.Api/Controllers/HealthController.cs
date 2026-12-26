
using Admosa.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Admosa.Api.Controllers;

[ApiController]
[Route("api/health")]
[AllowAnonymous]
public class HealthController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly string _storagePath;

    public HealthController(
        ApplicationDbContext db,
        IConfiguration configuration)
    {
        _db = db;

        var configuredPath = configuration["Storage:RootPath"];

        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            throw new InvalidOperationException(
                "No se ha configurado Storage:RootPath.");
        }

        _storagePath = Path.GetFullPath(configuredPath);
    }

    [HttpGet]
    public async Task<IActionResult> GetHealth(
        CancellationToken cancellationToken)
    {
        var databaseAvailable = false;
        var storageAvailable = false;

        try
        {
            databaseAvailable =
                await _db.Database.CanConnectAsync(cancellationToken);
        }
        catch
        {
            databaseAvailable = false;
        }

        try
        {
            Directory.CreateDirectory(_storagePath);

            var testFile = Path.Combine(
                _storagePath,
                $".health-{Guid.NewGuid():N}.tmp");

            await System.IO.File.WriteAllTextAsync(
                testFile,
                "health-check",
                cancellationToken);

            System.IO.File.Delete(testFile);

            storageAvailable = true;
        }
        catch
        {
            storageAvailable = false;
        }

        var healthy = databaseAvailable && storageAvailable;

        var result = new
        {
            status = healthy ? "Healthy" : "Unhealthy",
            timestamp = DateTimeOffset.UtcNow,
            checks = new
            {
                database = databaseAvailable ? "Healthy" : "Unhealthy",
                storage = storageAvailable ? "Healthy" : "Unhealthy"
            }
        };

        return healthy
            ? Ok(result)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, result);
    }
}
