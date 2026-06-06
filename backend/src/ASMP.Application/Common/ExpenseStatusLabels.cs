namespace ASMP.Application.Common;

public static class ExpenseStatusLabels
{
    private static readonly Dictionary<byte, string> Labels = new()
    {
        [1] = "مسودة",
        [2] = "مرحّل",
        [3] = "ملغى",
    };

    public static string Label(byte status) =>
        Labels.TryGetValue(status, out var name) ? name : status.ToString();
}
