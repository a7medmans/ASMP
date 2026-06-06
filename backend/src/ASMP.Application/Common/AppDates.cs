namespace ASMP.Application.Common;

/// <summary>Business calendar (Arabia / Riyadh) for invoice dates and daily KPIs.</summary>
public static class AppDates
{
    private static readonly TimeZoneInfo BusinessZone = ResolveBusinessZone();

    public static DateOnly Today =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BusinessZone));

    public static DateTime NowLocal =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BusinessZone);

    public static DateOnly FromUtc(DateTime utc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, BusinessZone));

    private static TimeZoneInfo ResolveBusinessZone()
    {
        foreach (var id in new[] { "Asia/Riyadh", "Arab Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
                /* try next */
            }
        }

        return TimeZoneInfo.Utc;
    }
}
