
using Admosa.Application.Files;
using Admosa.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Admosa.IntegrationTests;

public class AdmosaWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection =
        new("Data Source=:memory:");

    public AdmosaWebApplicationFactory()
    {
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ApplicationDbContext>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();

            var providerConfigurations = services
                .Where(service =>
                    service.ServiceType.IsGenericType &&
                    service.ServiceType.GetGenericTypeDefinition().FullName ==
                    "Microsoft.EntityFrameworkCore.Infrastructure.IDbContextOptionsConfiguration`1" &&
                    service.ServiceType.GenericTypeArguments[0] ==
                    typeof(ApplicationDbContext))
                .ToList();

            foreach (var descriptor in providerConfigurations)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseSqlite(_connection);
            });

            // Almacenamiento simulado exclusivo para las pruebas.
            services.RemoveAll<IFileStorageService>();

            services.AddSingleton<TestFileStorageService>();

            services.AddSingleton<IFileStorageService>(provider =>
                provider.GetRequiredService<TestFileStorageService>());
        });
    }

    public async Task InitializeDatabaseAsync()
    {
        using var scope = Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        await context.Database.EnsureCreatedAsync();
    }

    public async Task InitializeTestDataAsync()
    {
        await InitializeDatabaseAsync();

        using var scope = Services.CreateScope();

        await IntegrationTestData.SeedAsync(scope.ServiceProvider);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
