
using Admosa.Domain.Entities;
using Admosa.Application.Users;
using Admosa.Infrastructure.Files;
using Admosa.Infrastructure.Identity;
using Admosa.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Admosa.UnitTests;

public class FileAccessServiceTests
{
    private readonly Guid _operationsAreaId =
        Guid.Parse("11111111-1111-1111-1111-111111111111");

    private readonly Guid _technologyAreaId =
        Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly Guid _adminId =
        Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private readonly Guid _managerId =
        Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private readonly Guid _areaHeadId =
        Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    private readonly Guid _operationsUserId =
        Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    private readonly Guid _technologyUserId =
        Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    private readonly Guid _operationsFileId =
        Guid.Parse("10000000-0000-0000-0000-000000000001");

    private readonly Guid _technologyFileId =
        Guid.Parse("10000000-0000-0000-0000-000000000002");

    private readonly Guid _managerFileId =
        Guid.Parse("10000000-0000-0000-0000-000000000003");

    private readonly Guid _deletedFileId =
        Guid.Parse("10000000-0000-0000-0000-000000000004");

    private ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(options);

        SeedDatabase(context);

        return context;
    }

    private void SeedDatabase(ApplicationDbContext context)
    {
        var adminRoleId = Guid.NewGuid();
        var managerRoleId = Guid.NewGuid();
        var areaHeadRoleId = Guid.NewGuid();
        var standardRoleId = Guid.NewGuid();

        context.Areas.AddRange(
            new Area
            {
                Id = _operationsAreaId,
                Name = "Operaciones"
            },
            new Area
            {
                Id = _technologyAreaId,
                Name = "Tecnología"
            });

        context.Roles.AddRange(
            new ApplicationRole
            {
                Id = adminRoleId,
                Name = UserRoleRules.Admin,
                NormalizedName = UserRoleRules.Admin.ToUpperInvariant()
            },
            new ApplicationRole
            {
                Id = managerRoleId,
                Name = UserRoleRules.Manager,
                NormalizedName = UserRoleRules.Manager.ToUpperInvariant()
            },
            new ApplicationRole
            {
                Id = areaHeadRoleId,
                Name = UserRoleRules.AreaHead,
                NormalizedName = UserRoleRules.AreaHead.ToUpperInvariant()
            },
            new ApplicationRole
            {
                Id = standardRoleId,
                Name = UserRoleRules.StandardUser,
                NormalizedName = UserRoleRules.StandardUser.ToUpperInvariant()
            });

        context.Users.AddRange(
            CreateUser(_adminId, "Administrador", null),
            CreateUser(_managerId, "Gerente", null),
            CreateUser(_areaHeadId, "Jefe Operaciones", _operationsAreaId),
            CreateUser(_operationsUserId, "Usuario Operaciones", _operationsAreaId),
            CreateUser(_technologyUserId, "Usuario Tecnología", _technologyAreaId));

        context.UserRoles.AddRange(
            CreateUserRole(_adminId, adminRoleId),
            CreateUserRole(_managerId, managerRoleId),
            CreateUserRole(_areaHeadId, areaHeadRoleId),
            CreateUserRole(_operationsUserId, standardRoleId),
            CreateUserRole(_technologyUserId, standardRoleId));

        context.UserManagedAreas.Add(
            new UserManagedArea
            {
                UserId = _managerId,
                AreaId = _operationsAreaId,
                AssignedAt = DateTime.UtcNow
            });

        context.StoredFiles.AddRange(
            CreateFile(
                _operationsFileId,
                _operationsUserId,
                _operationsAreaId,
                "Archivo Operaciones"),

            CreateFile(
                _technologyFileId,
                _technologyUserId,
                _technologyAreaId,
                "Archivo Tecnología"),

            CreateFile(
                _managerFileId,
                _managerId,
                null,
                "Archivo Gerente"),

            new StoredFile
            {
                Id = _deletedFileId,
                OwnerUserId = _operationsUserId,
                AreaId = _operationsAreaId,
                OwnerNameSnapshot = "Usuario Operaciones",
                OriginalName = "Archivo eliminado",
                StorageKey = Guid.NewGuid().ToString("N"),
                ContentType = "text/plain",
                SizeBytes = 100,
                ChecksumSha256 = new string('A', 64),
                IsDeleted = true
            });

        context.SaveChanges();
    }

    private static ApplicationUser CreateUser(
        Guid id,
        string name,
        Guid? areaId)
    {
        return new ApplicationUser
        {
            Id = id,
            UserName = name,
            NormalizedUserName = name.ToUpperInvariant(),
            FullName = name,
            AreaId = areaId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static IdentityUserRole<Guid> CreateUserRole(
        Guid userId,
        Guid roleId)
    {
        return new IdentityUserRole<Guid>
        {
            UserId = userId,
            RoleId = roleId
        };
    }

    private static StoredFile CreateFile(
        Guid id,
        Guid ownerId,
        Guid? areaId,
        string name)
    {
        return new StoredFile
        {
            Id = id,
            OwnerUserId = ownerId,
            AreaId = areaId,
            OwnerNameSnapshot = name,
            OriginalName = name + ".txt",
            StorageKey = Guid.NewGuid().ToString("N"),
            ContentType = "text/plain",
            SizeBytes = 100,
            ChecksumSha256 = new string('A', 64),
            IsDeleted = false
        };
    }

    [Fact]
    public async Task Admin_ShouldAccessAnyActiveFile()
    {
        using var context = CreateContext();
        var service = new FileAccessService(context);

        Assert.True(await service.CanAccessFileAsync(
            _adminId, _operationsFileId));

        Assert.True(await service.CanAccessFileAsync(
            _adminId, _technologyFileId));
    }

    [Fact]
    public async Task StandardUser_ShouldOnlyAccessOwnFiles()
    {
        using var context = CreateContext();
        var service = new FileAccessService(context);

        Assert.True(await service.CanAccessFileAsync(
            _operationsUserId, _operationsFileId));

        Assert.False(await service.CanAccessFileAsync(
            _operationsUserId, _technologyFileId));
    }

    [Fact]
    public async Task AreaHead_ShouldAccessStandardUsersFilesInOwnArea()
    {
        using var context = CreateContext();
        var service = new FileAccessService(context);

        Assert.True(await service.CanAccessFileAsync(
            _areaHeadId, _operationsFileId));

        Assert.False(await service.CanAccessFileAsync(
            _areaHeadId, _technologyFileId));
    }

    [Fact]
    public async Task AreaHead_ShouldNotAccessManagerFiles()
    {
        using var context = CreateContext();
        var service = new FileAccessService(context);

        Assert.False(await service.CanAccessFileAsync(
            _areaHeadId, _managerFileId));
    }

    [Fact]
    public async Task Manager_ShouldAccessFilesFromAssignedArea()
    {
        using var context = CreateContext();
        var service = new FileAccessService(context);

        Assert.True(await service.CanAccessFileAsync(
            _managerId, _operationsFileId));

        Assert.True(await service.CanAccessFileAsync(
            _managerId, _managerFileId));
    }

    [Fact]
    public async Task Manager_ShouldNotAccessUnassignedArea()
    {
        using var context = CreateContext();
        var service = new FileAccessService(context);

        Assert.False(await service.CanAccessFileAsync(
            _managerId, _technologyFileId));
    }

    [Fact]
    public async Task AnyRole_ShouldNotAccessDeletedFile()
    {
        using var context = CreateContext();
        var service = new FileAccessService(context);

        Assert.False(await service.CanAccessFileAsync(
            _adminId, _deletedFileId));

        Assert.False(await service.CanAccessFileAsync(
            _operationsUserId, _deletedFileId));
    }

    [Fact]
    public async Task InactiveUser_ShouldNotAccessFiles()
    {
        using var context = CreateContext();

        var user = await context.Users.FindAsync(_operationsUserId);
        Assert.NotNull(user);

        user.IsActive = false;
        await context.SaveChangesAsync();

        var service = new FileAccessService(context);

        Assert.False(await service.CanAccessFileAsync(
            _operationsUserId, _operationsFileId));
    }

    [Fact]
    public async Task NonexistentFile_ShouldBeDenied()
    {
        using var context = CreateContext();
        var service = new FileAccessService(context);

        Assert.False(await service.CanAccessFileAsync(
            _adminId, Guid.NewGuid()));
    }
}
