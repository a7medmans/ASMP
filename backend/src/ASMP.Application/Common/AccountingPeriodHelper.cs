namespace ASMP.Application.Common;

public static class AccountingPeriodHelper
{
    public static (DateOnly From, DateOnly To) DefaultRange(DateOnly? from, DateOnly? to)
    {
        var t = DateOnly.FromDateTime(DateTime.UtcNow);
        return (from ?? t.AddDays(-30), to ?? t);
    }

    /// <summary>نفس منطق الواجهة: فترة سابقة بنفس طول الفترة الحالية.</summary>
    public static (DateOnly From, DateOnly To) PreviousPeriod(DateOnly from, DateOnly to)
    {
        if (to < from)
            return (from, to);

        var lengthDays = to.DayNumber - from.DayNumber;
        var prevEnd = from.AddDays(-1);
        var prevStart = prevEnd.AddDays(-lengthDays);
        return (prevStart, prevEnd);
    }

    public static decimal VariancePercent(decimal current, decimal previous)
    {
        if (previous == 0m)
            return current == 0m ? 0m : 0m; // caller shows "—" when previous is 0 and current != 0

        return (current - previous) / Math.Abs(previous) * 100m;
    }

    public static bool ShowVariancePercent(decimal current, decimal previous) =>
        previous != 0m || current == 0m;
}
