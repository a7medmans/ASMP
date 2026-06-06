namespace ASMP.Application.Auth;

public static class PermissionLabels
{
    public static string LabelAr(string code) => Labels.TryGetValue(code, out var label) ? label : code;

    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        [Permissions.CustomersRead] = "قراءة العملاء",
        [Permissions.CustomersWrite] = "تعديل العملاء",
        [Permissions.CustomersDelete] = "حذف العملاء",
        [Permissions.VehiclesRead] = "قراءة المركبات",
        [Permissions.VehiclesWrite] = "تعديل المركبات",
        [Permissions.VehiclesDelete] = "حذف المركبات",
        [Permissions.UsersRead] = "عرض المستخدمين",
        [Permissions.UsersWrite] = "إنشاء/تعديل المستخدمين",
        [Permissions.UsersManage] = "إدارة المستخدمين (تعطيل، فروع)",
        [Permissions.BranchesRead] = "عرض الفروع",
        [Permissions.BranchesWrite] = "إدارة الفروع",
        [Permissions.SalesRead] = "قراءة المبيعات",
        [Permissions.SalesWrite] = "تعديل المبيعات",
        [Permissions.PurchasesRead] = "قراءة المشتريات",
        [Permissions.PurchasesWrite] = "تعديل المشتريات",
        [Permissions.InventoryRead] = "قراءة المخزون",
        [Permissions.InventoryWrite] = "تعديل المخزون",
        [Permissions.WorkshopRead] = "قراءة مركز الخدمة",
        [Permissions.WorkshopWrite] = "تعديل مركز الخدمة",
        [Permissions.ReportsRead] = "التقارير",
        [Permissions.AccountingRead] = "قراءة المحاسبة",
        [Permissions.AccountingWrite] = "تعديل المحاسبة",
        [Permissions.NotificationsRead] = "قراءة الإشعارات",
        [Permissions.NotificationsWrite] = "إرسال الإشعارات",
        [Permissions.NotificationsManage] = "إدارة الإشعارات",
    };

    public static string ModuleFromCode(string code)
    {
        var idx = code.IndexOf(':');
        return idx > 0 ? code[..idx] : code;
    }

    public static string ModuleLabelAr(string module) =>
        Modules.TryGetValue(module, out var label) ? label : module;

    private static readonly Dictionary<string, string> Modules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["customers"] = "العملاء",
        ["vehicles"] = "المركبات",
        ["users"] = "المستخدمون",
        ["branches"] = "الفروع",
        ["sales"] = "المبيعات",
        ["purchases"] = "المشتريات",
        ["inventory"] = "المخزون",
        ["workshop"] = "مركز الخدمة",
        ["reports"] = "التقارير",
        ["accounting"] = "المحاسبة",
        ["notifications"] = "الإشعارات",
    };
}
