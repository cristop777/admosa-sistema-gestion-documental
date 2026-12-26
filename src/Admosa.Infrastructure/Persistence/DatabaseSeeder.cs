
using Admosa.Domain.Entities;
using Admosa.Application.Users;
using Admosa.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Admosa.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
        var configuration = services.GetRequiredService<IConfiguration>();

        // 1. Crear roles
        foreach (var roleName in UserRoleRules.AllowedRoles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(
                    new ApplicationRole { Name = roleName });

                if (!result.Succeeded)
                    throw new InvalidOperationException(
                        $"No se pudo crear el rol {roleName}: " +
                        string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        // 2. Crear áreas
        var operations = await context.Areas
            .FirstOrDefaultAsync(a => a.Name == "Operaciones");

        if (operations is null)
        {
            operations = new Area
            {
                Name = "Operaciones",
                Description = "Área de operaciones de ADMOSA"
            };

            context.Areas.Add(operations);
        }

        var technology = await context.Areas
            .FirstOrDefaultAsync(a => a.Name == "Tecnología");

        if (technology is null)
        {
            technology = new Area
            {
                Name = "Tecnología",
                Description = "Área de tecnología de ADMOSA"
            };

            context.Areas.Add(technology);
        }

        await context.SaveChangesAsync();

        // 3. Leer contraseñas individuales
        var passwords = new Dictionary<string, string>
        {
            ["Admin"] = GetPassword(configuration, "Admin"),
            ["Manager"] = GetPassword(configuration, "Manager"),
            ["AreaHead"] = GetPassword(configuration, "AreaHead"),
            ["OperationsUser"] = GetPassword(configuration, "OperationsUser"),
            ["TechnologyUser"] = GetPassword(configuration, "TechnologyUser")
        };

        var resetExistingPasswords =
            configuration.GetValue<bool>("Seed:ResetPasswords");

        // 4. Crear usuarios y actualizar contraseñas si corresponde
        var admin = await CreateOrUpdateUserAsync(
            userManager,
            "Administrador ADMOSA",
            "admin@admosa.local",
            UserRoleRules.Admin,
            null,
            passwords["Admin"],
            resetExistingPasswords);

        var manager = await CreateOrUpdateUserAsync(
            userManager,
            "Gerente ADMOSA",
            "gerente@admosa.local",
            UserRoleRules.Manager,
            null,
            passwords["Manager"],
            resetExistingPasswords);

        await CreateOrUpdateUserAsync(
            userManager,
            "Jefe de Operaciones",
            "jefe@admosa.local",
            UserRoleRules.AreaHead,
            operations.Id,
            passwords["AreaHead"],
            resetExistingPasswords);

        await CreateOrUpdateUserAsync(
            userManager,
            "Usuario Operaciones",
            "usuario.operaciones@admosa.local",
            UserRoleRules.StandardUser,
            operations.Id,
            passwords["OperationsUser"],
            resetExistingPasswords);

        await CreateOrUpdateUserAsync(
            userManager,
            "Usuario Tecnología",
            "usuario.tecnologia@admosa.local",
            UserRoleRules.StandardUser,
            technology.Id,
            passwords["TechnologyUser"],
            resetExistingPasswords);

        // 5. Asignar área al gerente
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

    private static string GetPassword(
        IConfiguration configuration,
        string userKey)
    {
        var password = configuration[$"Seed:Passwords:{userKey}"];

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                $"No se configuró la contraseña Seed:Passwords:{userKey}.");
        }

        if (password.Length < 12)
        {
            throw new InvalidOperationException(
                $"La contraseña para {userKey} debe tener al menos 12 caracteres.");
        }

        return password;
    }

    private static async Task<ApplicationUser> CreateOrUpdateUserAsync(
        UserManager<ApplicationUser> userManager,
        string fullName,
        string email,
        string role,
        Guid? areaId,
        string password,
        bool resetExistingPassword)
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

            var createResult = await userManager.CreateAsync(user, password);

            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"No se pudo crear {email}: " +
                    string.Join(", ", createResult.Errors.Select(e => e.Description)));
            }
        }
        else
        {
            if (user.AreaId != areaId)
            {
                throw new InvalidOperationException(
                    $"El usuario {email} ya existe con un área diferente.");
            }

            if (resetExistingPassword)
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(user);

                var resetResult = await userManager.ResetPasswordAsync(
                    user,
                    token,
                    password);

                if (!resetResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"No se pudo actualizar la contraseña de {email}: " +
                        string.Join(", ", resetResult.Errors.Select(e => e.Description)));
                }
            }
        }

        var existingRoles = await userManager.GetRolesAsync(user);

        if (existingRoles.Count == 0)
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"No se pudo asignar el rol {role} a {email}: " +
                    string.Join(", ", roleResult.Errors.Select(e => e.Description)));
            }
        }
        else if (existingRoles.Count != 1 || existingRoles[0] != role)
        {
            throw new InvalidOperationException(
                $"El usuario {email} tiene una asignación de roles incompatible.");
        }

        return user;
    }
}
