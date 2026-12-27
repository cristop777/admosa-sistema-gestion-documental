
using Admosa.Api.Services;
using System.Diagnostics;
using System.Threading.RateLimiting;
using Admosa.Api.Middleware;
using Admosa.Application.Files;
using Admosa.Infrastructure.Files;
using Admosa.Infrastructure.Identity;
using Admosa.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. Base de datos PostgreSQL
// ==========================================

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "No se encontró la cadena de conexión DefaultConnection.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseNpgsql(connectionString);
});

// ==========================================
// 2. Registro de servicios
// ==========================================

builder.Services.AddHttpClient();

builder.Services.AddScoped<IFileAccessService, FileAccessService>();

var storageProvider =
    builder.Configuration["Storage:Provider"] ?? "Local";

if (storageProvider.Equals(
    "Supabase",
    StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<
        IFileStorageService,
        SupabaseFileStorageService>();
}
else if (storageProvider.Equals(
    "Local",
    StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<
        IFileStorageService,
        LocalFileStorageService>();
}
else
{
    throw new InvalidOperationException(
        $"Proveedor de almacenamiento no soportado: {storageProvider}");
}

builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddScoped<AuditLogService>();

// ==========================================
// 3. ASP.NET Core Identity
// ==========================================

builder.Services
    .AddIdentity<ApplicationUser, ApplicationRole>(options =>
    {
        options.Password.RequiredLength = 12;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;

        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.AllowedForNewUsers = true;

        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedEmail = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// ==========================================
// 4. Configuración de cookies
// ==========================================

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "Admosa.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;

    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;

    options.LoginPath = "/api/auth/login";
    options.AccessDeniedPath = "/api/auth/access-denied";
});

// ==========================================
// 5. Rate limiting para inicio de sesión
// ==========================================

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("login", httpContext =>
    {
        var ipAddress =
            ClientIpAddressResolver.GetRemoteIp(httpContext)
            ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            ipAddress,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                QueueProcessingOrder =
                    QueueProcessingOrder.OldestFirst,
                AutoReplenishment = true
            });
    });
});

// ==========================================
// 6. Autorización
// ==========================================

builder.Services.AddAuthorization();

// ==========================================
// 7. Controladores y OpenAPI
// ==========================================

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// ==========================================
// 8. Construcción de la aplicación
// ==========================================

var app = builder.Build();

// ==========================================
// Inicialización de datos de desarrollo
// ==========================================

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();

    await DatabaseSeeder.SeedAsync(scope.ServiceProvider);
}

// ==========================================
// 9. Pipeline HTTP
// ==========================================

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Request ID y logging de peticiones HTTP.
app.Use(async (context, next) =>
{
    var requestId = Activity.Current?.TraceId.ToString()
        ?? Guid.NewGuid().ToString("N");

    context.TraceIdentifier = requestId;

    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Request-ID"] = requestId;
        return Task.CompletedTask;
    });

    var logger = context.RequestServices
        .GetRequiredService<ILogger<Program>>();

    var stopwatch = Stopwatch.StartNew();

    try
    {
        await next();
    }
    finally
    {
        stopwatch.Stop();

        logger.LogInformation(
            "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMilliseconds} ms. RequestId: {RequestId}",
            context.Request.Method,
            context.Request.Path,
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds,
            requestId);
    }
});

// Cabeceras HTTP básicas de seguridad.
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] =
        "strict-origin-when-cross-origin";
    context.Response.Headers["Permissions-Policy"] =
        "camera=(), microphone=(), geolocation=()";

    await next();
});

app.UseRateLimiter();

app.UseAuthentication();

// Verifica que el usuario siga activo.
app.UseMiddleware<ActiveUserMiddleware>();

app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
