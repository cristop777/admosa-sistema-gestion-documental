using System.Net;
using System.Net.Http.Json;
using System.Text;
using Admosa.Domain.Enums;
using Admosa.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Admosa.IntegrationTests;

public class FileAuditTests
{
    private const string TestIp = "203.0.113.40";

    [Fact]
    public async Task UploadFile_ShouldRegisterAuditWithSourceIp()
    {
        using var factory = new AdmosaWebApplicationFactory();
        await factory.InitializeTestDataAsync();

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            IntegrationTestData.StandardUserEmail);

        client.DefaultRequestHeaders.Add("X-Forwarded-For", TestIp);

        using var form = new MultipartFormDataContent();

        var fileContent = new ByteArrayContent(
            Encoding.UTF8.GetBytes("Contenido de archivo para auditoria."));

        fileContent.Headers.ContentType =
            new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");

        form.Add(fileContent, "file", "auditoria.txt");

        var response = await client.PostAsync(
            "/api/files/upload",
            form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        await AssertAuditAsync(
            factory,
            AuditAction.FileUploaded,
            TestIp,
            "auditoria.txt");
    }

    [Fact]
    public async Task DownloadFile_ShouldRegisterAuditWithSourceIp()
    {
        using var factory = new AdmosaWebApplicationFactory();
        await factory.InitializeTestDataAsync();

        var files = await IntegrationFileData.SeedFilesAsync(
            factory.Services);

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            IntegrationTestData.StandardUserEmail);

        client.DefaultRequestHeaders.Add("X-Forwarded-For", TestIp);

        var fileId = files["operaciones.txt"];

        var response = await client.GetAsync(
            $"/api/files/{fileId}/download");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await AssertAuditAsync(
            factory,
            AuditAction.FileDownloaded,
            TestIp,
            "operaciones.txt");
    }

    [Fact]
    public async Task DeleteFile_ShouldRegisterAuditWithSourceIp()
    {
        using var factory = new AdmosaWebApplicationFactory();
        await factory.InitializeTestDataAsync();

        var files = await IntegrationFileData.SeedFilesAsync(
            factory.Services);

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            IntegrationTestData.StandardUserEmail);

        client.DefaultRequestHeaders.Add("X-Forwarded-For", TestIp);

        var fileId = files["operaciones.txt"];

        var response = await client.DeleteAsync(
            $"/api/files/{fileId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await AssertAuditAsync(
            factory,
            AuditAction.FileDeleted,
            TestIp,
            "operaciones.txt");
    }

    [Fact]
    public async Task DownloadOtherUserFile_ShouldRegisterDeniedAuditWithSourceIp()
    {
        using var factory = new AdmosaWebApplicationFactory();
        await factory.InitializeTestDataAsync();

        var files = await IntegrationFileData.SeedFilesAsync(
            factory.Services);

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            IntegrationTestData.StandardUserEmail);

        client.DefaultRequestHeaders.Add("X-Forwarded-For", TestIp);

        var fileId = files["tecnologia.txt"];

        var response = await client.GetAsync(
            $"/api/files/{fileId}/download");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        await AssertAuditAsync(
            factory,
            AuditAction.AccessDenied,
            TestIp,
            "tecnologia.txt");
    }

    [Fact]
    public async Task DeleteOtherUserFile_ShouldRegisterDeniedAuditWithSourceIp()
    {
        using var factory = new AdmosaWebApplicationFactory();
        await factory.InitializeTestDataAsync();

        var files = await IntegrationFileData.SeedFilesAsync(
            factory.Services);

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            IntegrationTestData.StandardUserEmail);

        client.DefaultRequestHeaders.Add("X-Forwarded-For", TestIp);

        var fileId = files["tecnologia.txt"];

        var response = await client.DeleteAsync(
            $"/api/files/{fileId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        await AssertAuditAsync(
            factory,
            AuditAction.AccessDenied,
            TestIp,
            "tecnologia.txt");
    }

    private static async Task AssertAuditAsync(
        AdmosaWebApplicationFactory factory,
        AuditAction action,
        string expectedIp,
        string expectedFileName)
    {
        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var audit = await context.AuditLogs
            .Where(log =>
                log.Action == action &&
                log.FileNameSnapshot == expectedFileName)
            .OrderByDescending(log => log.OccurredAt)
            .FirstOrDefaultAsync();

        Assert.NotNull(audit);
        Assert.Equal(expectedIp, audit.SourceIp);
        Assert.Equal(expectedFileName, audit.FileNameSnapshot);
    }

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

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                Email = email,
                Password = IntegrationTestData.Password,
                RememberMe = false
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return client;
    }
}
