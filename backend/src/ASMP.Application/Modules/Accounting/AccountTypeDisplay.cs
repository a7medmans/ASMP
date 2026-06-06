namespace ASMP.Application.Modules.Accounting;

public static class AccountTypeDisplay
{
    private static readonly Dictionary<byte, string> Arabic = new()
    {
        [1] = "أصول",
        [2] = "خصوم",
        [3] = "حقوق ملكية",
        [4] = "إيرادات",
        [5] = "مصروفات",
        [6] = "تكلفة البضاعة المباعة",
    };

    public static string LocalizedName(byte id, string fallback) =>
        Arabic.GetValueOrDefault(id, fallback);
}
