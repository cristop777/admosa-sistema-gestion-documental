using Admosa.Application.Users;
using Admosa.Domain.Entities;
using Admosa.Infrastructure.Identity;
using Admosa.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Admosa.IntegrationTests;

public static class IntegrationTestData
{
    public const string Password = "TestPassword123!";

    public const string AdminEmail = "admin@test.admosa.local";
    public const string ManagerEmail = "manager@test.admosa.local";
    public const string AreaHeadEmail = "jefe@test.admosa.local";
    public const string StandardUserEmail = "usuario@test.admosa.local";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();

        var userManager =
            services.GetRequiredService<UserManager<ApplicationUser>>();

        var roleManager =
            services.GetRequiredService<RoleManager<ApplicationRole>>();

        // 1. Crear roles.
        foreach (var roleName in UserRoleRules.AllowedRoles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(
                    new ApplicationRole { Name = roleName });

                EnsureSuccess(result, $"Crear rol {roleName}");
            }
        }

        // 2. Crear áreas.
        var operations = await context.Areas
            .FirstOrDefaultAsync(x => x.Name == "Operaciones");

        if (operations is null)
        {
            operations = new Area
            {
                Name = "Operaciones",
                Description = "Área de pruebas de operaciones"
            };

            context.Areas.Add(operations);
            await context.SaveChangesAsync();
        }

        var technology = await context.Areas
            .FirstOrDefaultAsync(x => x.Name == "Tecnología");

        if (technology is null)
        {
            technology = new Area
            {
                Name = "Tecnología",
                Description = "Área de pruebas de tecnología"
            };

            context.Areas.Add(technology);
            await context.SaveChangesAsync();
        }

        // 3. Crear usuarios.
        var admin = await CreateUserAsync(
            userManager,
            "Administrador de pruebas",
            AdminEmail,
            UserRoleRules.Admin,
            null);

        var manager = await CreateUserAsync(
            userManager,
            "Gerente de pruebas",
            ManagerEmail,
            UserRoleRules.Manager,
            null);

        await CreateUserAsync(
            userManager,
            "Jefe de Operaciones",
            AreaHeadEmail,
            UserRoleRules.AreaHead,
            operations.Id);

        await CreateUserAsync(
            userManager,
            "Usuario de Operaciones",
            StandardUserEmail,
            UserRoleRules.StandardUser,
            operations.Id);

        await CreateUserAsync(
            userManager,
            "Usuario de Tecnología",
            "tecnologia@test.admosa.local",
            UserRoleRules.StandardUser,
            technology.Id);

        // 4. Asignar Operaciones al gerente.
        var assignmentExists = await context.UserManagedAreas
            .AnyAsync(x =>
                x.UserId == manager.Id &&
                x.AreaId == operations.Id);

        if (!assignmentExists)
        {
            context.UserManagedAreas.Add(new UserManagedArea
            {
                UserId = manager.Id,
                AreaId = operations.Id
            });

            await context.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> CreateUserAsync(
        UserManager<ApplicationUser> userManager,
        string fullName,
        string email,
        string role,
        Guid? areaId)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                AreaId = areaId,
                IsActive = true,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, Password);

            EnsureSuccess(result, $"Crear usuario {email}");
        }

        var roles = await userManager.GetRolesAsync(user);

        if (roles.Count == 0)
        {
            var result = await userManager.AddToRoleAsync(user, role);

            EnsureSuccess(result, $"Asignar rol {role} a {email}");
        }
        else if (roles.Count != 1 || roles[0] != role)
        {
            throw new InvalidOperationException(
                $"El usuario {email} tiene una asignación de roles incompatible.");
        }

        return user;
    }

    private static void EnsureSuccess(
        IdentityResult result,
        string operation)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"{operation}: " +
                string.Join(", ", result.Errors.Select(x => x.Description)));
        }
    }
}