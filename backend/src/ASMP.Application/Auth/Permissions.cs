using ASMP.Domain.Auth;

namespace ASMP.Application.Auth;

/// <summary>Permission codes — used in JWT claims and authorization policies.</summary>
public static class Permissions
{
    public const string CustomersRead = "customers:read";
    public const string CustomersWrite = "customers:write";
    public const string CustomersDelete = "customers:delete";

    public const string VehiclesRead = "vehicles:read";
    public const string VehiclesWrite = "vehicles:write";
    public const string VehiclesDelete = "vehicles:delete";

    public const string UsersRead = "users:read";
    public const string UsersWrite = "users:write";
    public const string UsersManage = "users:manage";

    public const string BranchesRead = "branches:read";
    public const string BranchesWrite = "branches:write";

    public const string SalesRead = "sales:read";
    public const string SalesWrite = "sales:write";

    public const string PurchasesRead = "purchases:read";
    public const string PurchasesWrite = "purchases:write";

    public const string InventoryRead = "inventory:read";
    public const string InventoryWrite = "inventory:write";

    public const string WorkshopRead = "workshop:read";
    public const string WorkshopWrite = "workshop:write";

    public const string ReportsRead = "reports:read";
    public const string AccountingRead = "accounting:read";
    public const string AccountingWrite = "accounting:write";

    public const string NotificationsRead = "notifications:read";
    public const string NotificationsWrite = "notifications:write";
    public const string NotificationsManage = "notifications:manage";

    public static IReadOnlyList<string> All { get; } =
    [
        CustomersRead, CustomersWrite, CustomersDelete,
        VehiclesRead, VehiclesWrite, VehiclesDelete,
        UsersRead, UsersWrite, UsersManage,
        BranchesRead, BranchesWrite,
        SalesRead, SalesWrite,
        PurchasesRead, PurchasesWrite,
        InventoryRead, InventoryWrite,
        WorkshopRead, WorkshopWrite,
        ReportsRead, AccountingRead, AccountingWrite,
        NotificationsRead, NotificationsWrite, NotificationsManage,
    ];

    public static IReadOnlyDictionary<string, IReadOnlyList<string>> RolePermissions { get; } =
        new Dictionary<string, IReadOnlyList<string>>
        {
            [SystemRoles.Admin] = All,
            [SystemRoles.Manager] =
            [
                CustomersRead, CustomersWrite, CustomersDelete,
                VehiclesRead, VehiclesWrite, VehiclesDelete,
                UsersRead, UsersWrite,
                BranchesRead,
                SalesRead, SalesWrite,
                PurchasesRead, PurchasesWrite,
                InventoryRead, InventoryWrite,
                WorkshopRead, WorkshopWrite,
                ReportsRead, AccountingRead,
                NotificationsRead, NotificationsWrite, NotificationsManage,
            ],
            [SystemRoles.Cashier] =
            [
                CustomersRead, CustomersWrite,
                VehiclesRead, VehiclesWrite,
                SalesRead, SalesWrite,
                PurchasesRead,
                InventoryRead,
                WorkshopRead, WorkshopWrite,
                ReportsRead,
                NotificationsRead, NotificationsWrite,
            ],
            [SystemRoles.Technician] =
            [
                CustomersRead,
                VehiclesRead, VehiclesWrite,
                WorkshopRead, WorkshopWrite,
                InventoryRead,
                NotificationsRead,
            ],
            [SystemRoles.Viewer] =
            [
                CustomersRead,
                VehiclesRead,
                SalesRead,
                PurchasesRead,
                InventoryRead,
                WorkshopRead,
                ReportsRead,
                NotificationsRead,
            ],
        };
}
