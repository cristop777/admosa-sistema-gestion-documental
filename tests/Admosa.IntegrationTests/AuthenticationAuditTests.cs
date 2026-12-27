using System.Net;
using System.Net.Http.Json;
using Admosa.Domain.Enums;
using Admosa.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Admosa.IntegrationTests;

public class AuthenticationAuditTests
{
    private const string TestIp = "203.0.113.25";

    [Fact]
    public async Task LoginSuccess_ShouldRegisterAuditWithSourceIp()
    {
        using var factory = new AdmosaWebApplicationFactory();
        await factory.InitializeTestDataAsync();

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Forwarded-For", TestIp);

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                Email = IntegrationTestData.AdminEmail,
                Password = IntegrationTestData.Password,
                RememberMe = false
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var audit = await context.AuditLogs
            .OrderByDescending(log => log.OccurredAt)
            .FirstOrDefaultAsync(log =>
                log.Action == AuditAction.LoginSuccess);

        Assert.NotNull(audit);
        Assert.Equal(TestIp, audit.SourceIp);
        Assert.Equal("Administrador de pruebas", audit.ActorNameSnapshot);
    }

    [Fact]
    public async Task LoginFailed_ShouldRegisterAuditWithSourceIp()
    {
        using var factory = new AdmosaWebApplicationFactory();
        await factory.InitializeTestDataAsync();

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Forwarded-For", TestIp);

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                Email = IntegrationTestData.AdminEmail,
                Password = "WrongPassword123!",
                RememberMe = false
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var audit = await context.AuditLogs
            .OrderByDescending(log => log.OccurredAt)
            .FirstOrDefaultAsync(log =>
                log.Action == AuditAction.LoginFailed);

        Assert.NotNull(audit);
        Assert.Equal(TestIp, audit.SourceIp);
        Assert.Equal("Administrador de pruebas", audit.ActorNameSnapshot);
    }

    [Fact]
    public async Task LoginUnknownUser_ShouldRegisterAuditWithSourceIp()
    {
        using var factory = new AdmosaWebApplicationFactory();
        await factory.InitializeTestDataAsync();

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Forwarded-For", TestIp);

        const string unknownEmail = "desconocido@test.admosa.local";

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                Email = unknownEmail,
                Password = IntegrationTestData.Password,
                RememberMe = false
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var audit = await context.AuditLogs
            .OrderByDescending(log => log.OccurredAt)
            .FirstOrDefaultAsync(log =>
                log.Action == AuditAction.LoginFailed &&
                log.ActorNameSnapshot == unknownEmail);

        Assert.NotNull(audit);
        Assert.Equal(TestIp, audit.SourceIp);
        Assert.Null(audit.ActorUserId);
    }

    [Fact]
    public async Task Logout_ShouldRegisterAuditWithSourceIp()
    {
        using var factory = new AdmosaWebApplicationFactory();
        await factory.InitializeTestDataAsync();

        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                HandleCookies = true
            });

        client.DefaultRequestHeaders.Add("X-Forwarded-For", TestIp);

        var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                Email = IntegrationTestData.AdminEmail,
                Password = IntegrationTestData.Password,
                RememberMe = false
            });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var logoutResponse = await client.PostAsync(
            "/api/auth/logout",
            null);

        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var audit = await context.AuditLogs
            .OrderByDescending(log => log.OccurredAt)
            .FirstOrDefaultAsync(log =>
                log.Action == AuditAction.Logout);

        Assert.NotNull(audit);
        Assert.Equal(TestIp, audit.SourceIp);
        Assert.Equal("Administrador de pruebas", audit.ActorNameSnapshot);
    }
}
