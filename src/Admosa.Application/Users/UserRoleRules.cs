
namespace Admosa.Application.Users;

public static class UserRoleRules
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string AreaHead = "AreaHead";
    public const string StandardUser = "StandardUser";

    public static readonly string[] AllowedRoles =
    [
        Admin,
        Manager,
        AreaHead,
        StandardUser
    ];

    public static bool RequiresArea(string role)
    {
        return role == AreaHead || role == StandardUser;
    }

    public static bool CanManageAreas(string role)
    {
        return role == Manager || role == Admin;
    }

    public static bool IsValidRole(string role)
    {
        return AllowedRoles.Contains(role);
    }
}
