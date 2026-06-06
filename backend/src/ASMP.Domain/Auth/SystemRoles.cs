namespace ASMP.Domain.Auth;

/// <summary>System role codes aligned with ASP.NET Identity role names.</summary>
public static class SystemRoles
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Cashier = "Cashier";
    public const string Technician = "Technician";
    public const string Viewer = "Viewer";

    public static IReadOnlyList<string> All { get; } =
        [Admin, Manager, Cashier, Technician, Viewer];
}

public enum UserRole : byte
{
    Admin = 1,
    Manager = 2,
    Cashier = 3,
    Technician = 4,
    Viewer = 5,
}

public static class UserRoleMapper
{
    public static string ToRoleName(UserRole role) => role switch
    {
        UserRole.Admin => SystemRoles.Admin,
        UserRole.Manager => SystemRoles.Manager,
        UserRole.Cashier => SystemRoles.Cashier,
        UserRole.Technician => SystemRoles.Technician,
        UserRole.Viewer => SystemRoles.Viewer,
        _ => SystemRoles.Viewer,
    };

    public static UserRole FromRoleName(string role) => role switch
    {
        SystemRoles.Admin => UserRole.Admin,
        SystemRoles.Manager => UserRole.Manager,
        SystemRoles.Cashier => UserRole.Cashier,
        SystemRoles.Technician => UserRole.Technician,
        _ => UserRole.Viewer,
    };
}
