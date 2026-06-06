namespace ASMP.Application.Modules.Sales.Services;

public static class PosCalculator
{
    public sealed record LineCalc(decimal Subtotal, decimal TaxAmount, decimal LineTotal);

    public static LineCalc CalcLine(decimal quantity, decimal unitPrice, decimal lineDiscount, decimal taxRate)
    {
        var subtotal = Math.Max(0, quantity * unitPrice - lineDiscount);
        var tax = Math.Round(subtotal * taxRate / 100m, 2, MidpointRounding.AwayFromZero);
        return new LineCalc(subtotal, tax, subtotal + tax);
    }

    public static (decimal Subtotal, decimal TaxAmount, decimal GrandTotal) CalcInvoice(
        IEnumerable<(decimal Subtotal, decimal TaxAmount)> lines,
        decimal headerDiscount)
    {
        var subtotal = lines.Sum(l => l.Subtotal);
        var tax = lines.Sum(l => l.TaxAmount);
        var grand = Math.Max(0, subtotal + tax - headerDiscount);
        return (subtotal, tax, grand);
    }
}
