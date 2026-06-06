namespace ASMP.Application.Common;

public enum ReportGroupBy : byte
{
    Day = 1,
    Month = 2,
}

public static class ReportTrendGrouping
{
    public static ReportGroupBy Parse(string? value) =>
        value?.ToLowerInvariant() switch
        {
            "month" or "monthly" => ReportGroupBy.Month,
            _ => ReportGroupBy.Day,
        };

    public static string ToApiValue(ReportGroupBy groupBy) =>
        groupBy == ReportGroupBy.Month ? "month" : "day";
}
