using System.Net;
using System.Net.Http.Json;
using Admosa.Application.Files;
using Admosa.Domain.Enums;
using Admosa.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Admosa.IntegrationTests;

public class ApiAvailabilityTests
{
    [Fact]
    public async Task Api_ShouldStartSuccessfully()
    {
        using var factory = new AdmosaWebApplicationFactory();

        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();

        var response = await client.GetAsync("/");

        Assert.NotEqual(
            HttpStatusCode.InternalServerError,
            response.StatusCode);
    }

    [Fact]
    public async Task FilesEndpoint_WithoutAuthentication_ShouldReturn401()
    {
        using var factory = new AdmosaWebApplicationFactory();

        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/files");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithUnknownUser_ShouldReturn401()
    {
        using var factory = new AdmosaWebApplicationFactory();

        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();

        var request = new
        {
            Email = "noexiste@admosa.com",
            Password = "Password123!",
            RememberMe = false
        };

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithEmptyEmail_ShouldReturn400()
    {
        using var factory = new AdmosaWebApplicationFactory();

        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();

        var request = new
        {
            Email = "",
            Password = "Password123!",
            RememberMe = false
        };

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturn200()
    {
        using var factory = new AdmosaWebApplicationFactory();

        await factory.InitializeTestDataAsync();

        using var client = factory.CreateClient();

        var request = new
        {
            Email = IntegrationTestData.AdminEmail,
            Password = IntegrationTestData.Password,
            RememberMe = false
        };

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithIncorrectPassword_ShouldReturn401()
    {
        using var factory = new AdmosaWebApplicationFactory();

        await factory.InitializeTestDataAsync();

        using var client = factory.CreateClient();

        var request = new
        {
            Email = IntegrationTestData.AdminEmail,
            Password = "WrongPassword123!",
            RememberMe = false
        };

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // =====================================================
    // PRUEBAS DE VISIBILIDAD SEGÚN ROL
    // =====================================================

    [Fact]
    public async Task StandardUser_ShouldOnlySeeOwnFiles()
    {
        using var factory = new AdmosaWebApplicationFactory();

        await factory.InitializeTestDataAsync();
        await IntegrationFileData.SeedFilesAsync(factory.Services);

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            IntegrationTestData.StandardUserEmail);

        var response = await client.GetAsync("/api/files");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<PagedFileResult>();

        Assert.NotNull(result);

        Assert.Contains(result.Items,
            file => file.OriginalName == "operaciones.txt");

        Assert.DoesNotContain(result.Items,
            file => file.OriginalName == "jefe.txt");

        Assert.DoesNotContain(result.Items,
            file => file.OriginalName == "gerente.txt");
    }

    [Fact]
    public async Task AreaHead_ShouldSeeOwnAndStandardUsersFilesInArea()
    {
        using var factory = new AdmosaWebApplicationFactory();

        await factory.InitializeTestDataAsync();
        await IntegrationFileData.SeedFilesAsync(factory.Services);

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            IntegrationTestData.AreaHeadEmail);

        var response = await client.GetAsync("/api/files");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<PagedFileResult>();

        Assert.NotNull(result);

        Assert.Contains(result.Items,
            file => file.OriginalName == "jefe.txt");

        Assert.Contains(result.Items,
            file => file.OriginalName == "operaciones.txt");

        Assert.DoesNotContain(result.Items,
            file => file.OriginalName == "gerente.txt");

        Assert.DoesNotContain(result.Items,
            file => file.OriginalName == "tecnologia.txt");

        Assert.DoesNotContain(result.Items,
            file => file.OriginalName == "admin.txt");
    }

    [Fact]
    public async Task Manager_ShouldSeeFilesFromAssignedAreas()
    {
        using var factory = new AdmosaWebApplicationFactory();

        await factory.InitializeTestDataAsync();
        await IntegrationFileData.SeedFilesAsync(factory.Services);

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            IntegrationTestData.ManagerEmail);

        var response = await client.GetAsync("/api/files");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<PagedFileResult>();

        Assert.NotNull(result);

        Assert.Contains(result.Items,
            file => file.OriginalName == "gerente.txt");

        Assert.Contains(result.Items,
            file => file.OriginalName == "jefe.txt");

        Assert.Contains(result.Items,
            file => file.OriginalName == "operaciones.txt");

        Assert.DoesNotContain(result.Items,
            file => file.OriginalName == "tecnologia.txt");

        Assert.DoesNotContain(result.Items,
            file => file.OriginalName == "admin.txt");
    }

    [Fact]
    public async Task Admin_ShouldSeeAllFiles()
    {
        using var factory = new AdmosaWebApplicationFactory();

        await factory.InitializeTestDataAsync();
        await IntegrationFileData.SeedFilesAsync(factory.Services);

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            IntegrationTestData.AdminEmail);

        var response = await client.GetAsync("/api/files");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<PagedFileResult>();

        Assert.NotNull(result);
        Assert.Equal(5, result.TotalItems);
    }

    // =====================================================
    // PRUEBAS DE DESCARGA Y AUDITORÍA
    // =====================================================

    [Fact]
    public async Task StandardUser_DownloadOwnFile_ShouldReturn200AndContent()
    {
        using var factory = new AdmosaWebApplicationFactory();

        await factory.InitializeTestDataAsync();

        var files = await IntegrationFileData.SeedFilesAsync(
            factory.Services);

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            IntegrationTestData.StandardUserEmail);

        var fileId = files["operaciones.txt"];

        var response = await client.GetAsync(
            $"/api/files/{fileId}/download");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(
            "Contenido de prueba: operaciones.txt",
            content);

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        Assert.True(await context.AuditLogs.AnyAsync(log =>
            log.FileId == fileId &&
            log.Action == AuditAction.FileDownloaded));
    }

    [Fact]
    public async Task StandardUser_DownloadOtherUserFile_ShouldReturn404AndAuditDenial()
    {
        using var factory = new AdmosaWebApplicationFactory();

        await factory.InitializeTestDataAsync();

        var files = await IntegrationFileData.SeedFilesAsync(
            factory.Services);

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            IntegrationTestData.StandardUserEmail);

        var fileId = files["tecnologia.txt"];

        var response = await client.GetAsync(
            $"/api/files/{fileId}/download");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        Assert.True(await context.AuditLogs.AnyAsync(log =>
            log.FileId == fileId &&
            log.Action == AuditAction.AccessDenied));
    }

    // =====================================================
    // PRUEBAS DE ELIMINACIÓN LÓGICA Y AUDITORÍA
    // =====================================================

    [Fact]
    public async Task StandardUser_DeleteOwnFile_ShouldSoftDeleteAndAudit()
    {
        using var factory = new AdmosaWebApplicationFactory();

        await factory.InitializeTestDataAsync();

        var files = await IntegrationFileData.SeedFilesAsync(
            factory.Services);

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            IntegrationTestData.StandardUserEmail);

        var fileId = files["operaciones.txt"];

        var response = await client.DeleteAsync(
            $"/api/files/{fileId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var storedFile = await context.StoredFiles
            .FirstOrDefaultAsync(file => file.Id == fileId);

        Assert.NotNull(storedFile);
        Assert.True(storedFile.IsDeleted);
        Assert.NotNull(storedFile.DeletedAt);
        Assert.NotNull(storedFile.DeletedByUserId);

        Assert.True(await context.AuditLogs.AnyAsync(log =>
            log.FileId == fileId &&
            log.Action == AuditAction.FileDeleted));
    }

    [Fact]
    public async Task StandardUser_DeleteOtherUserFile_ShouldReturn404AndAuditDenial()
    {
        using var factory = new AdmosaWebApplicationFactory();

        await factory.InitializeTestDataAsync();

        var files = await IntegrationFileData.SeedFilesAsync(
            factory.Services);

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            IntegrationTestData.StandardUserEmail);

        var fileId = files["tecnologia.txt"];

        var response = await client.DeleteAsync(
            $"/api/files/{fileId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var storedFile = await context.StoredFiles
            .FirstOrDefaultAsync(file => file.Id == fileId);

        Assert.NotNull(storedFile);
        Assert.False(storedFile.IsDeleted);

        Assert.True(await context.AuditLogs.AnyAsync(log =>
            log.FileId == fileId &&
            log.Action == AuditAction.AccessDenied));
    }

    // =====================================================
    // MÉTODO AUXILIAR DE AUTENTICACIÓN
    // =====================================================

    private static async Task<HttpClient> CreateAuthenticatedClientAsync(
        AdmosaWebApplicationFactory factory,
        string email)
    {
        var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                HandleCookies = true
            });

        var request = new
        {
            Email = email,
            Password = IntegrationTestData.Password,
            RememberMe = false
        };

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return client;
    }
}