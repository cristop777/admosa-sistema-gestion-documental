using System.Text;
using Admosa.Domain.Entities;
using Admosa.Infrastructure.Identity;
using Admosa.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Admosa.IntegrationTests;

public static class IntegrationFileData
{
    public static async Task<Dictionary<string, Guid>> SeedFilesAsync(
        IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();

        var userManager =
            services.GetRequiredService<UserManager<ApplicationUser>>();

        var storage =
            services.GetRequiredService<TestFileStorageService>();

        var admin = await userManager.FindByEmailAsync(
            IntegrationTestData.AdminEmail);

        var manager = await userManager.FindByEmailAsync(
            IntegrationTestData.ManagerEmail);

        var areaHead = await userManager.FindByEmailAsync(
            IntegrationTestData.AreaHeadEmail);

        var operationsUser = await userManager.FindByEmailAsync(
            IntegrationTestData.StandardUserEmail);

        var technologyUser = await userManager.FindByEmailAsync(
            "tecnologia@test.admosa.local");

        if (admin is null ||
            manager is null ||
            areaHead is null ||
            operationsUser is null ||
            technologyUser is null)
        {
            throw new InvalidOperationException(
                "No se encontraron todos los usuarios de prueba.");
        }

        var files = new[]
        {
            CreateFile(admin, "admin.txt"),
            CreateFile(manager, "gerente.txt"),
            CreateFile(areaHead, "jefe.txt"),
            CreateFile(operationsUser, "operaciones.txt"),
            CreateFile(technologyUser, "tecnologia.txt")
        };

        foreach (var file in files)
        {
            var content = Encoding.UTF8.GetBytes(
                $"Contenido de prueba: {file.OriginalName}");

            storage.AddFile(file.StorageKey, content);
        }

        context.StoredFiles.AddRange(files);

        await context.SaveChangesAsync();

        return files.ToDictionary(
            file => file.OriginalName,
            file => file.Id);
    }

    private static StoredFile CreateFile(
        ApplicationUser owner,
        string fileName)
    {
        return new StoredFile
        {
            Id = Guid.NewGuid(),
            OwnerUserId = owner.Id,
            AreaId = owner.AreaId,
            OwnerNameSnapshot = owner.FullName,
            OriginalName = fileName,
            StorageKey = $"integration/{Guid.NewGuid():N}.txt",
            ContentType = "text/plain",
            SizeBytes = 10,
            ChecksumSha256 = new string('A', 64),
            IsDeleted = false,
            UploadedAt = DateTime.UtcNow
        };
    }
}
