using ASMP.Application.Modules.Reports.Dtos;

namespace ASMP.Application.Common;

public static class ReportTrendAggregator
{
    public static IReadOnlyList<SalesTrendPointDto> GroupSalesTrend(
        IReadOnlyList<SalesTrendPointDto> points,
        ReportGroupBy groupBy) =>
        groupBy switch
        {
            ReportGroupBy.Month => points
                .GroupBy(p => new { p.Date.Year, p.Date.Month })
                .Select(g => new SalesTrendPointDto(
                    new DateOnly(g.Key.Year, g.Key.Month, 1),
                    g.Sum(x => x.NetSales),
                    g.Sum(x => x.Returns),
                    g.Sum(x => x.InvoiceCount),
                    g.Sum(x => x.PosCount)))
                .OrderBy(x => x.Date)
                .ToList(),
            _ => points,
        };

    public static IReadOnlyList<ProductTrendPointDto> GroupProductTrend(
        IReadOnlyList<ProductTrendPointDto> points,
        ReportGroupBy groupBy) =>
        groupBy switch
        {
            ReportGroupBy.Month => points
                .GroupBy(p => new { p.Date.Year, p.Date.Month })
                .Select(g => new ProductTrendPointDto(
                    new DateOnly(g.Key.Year, g.Key.Month, 1),
                    g.Sum(x => x.Revenue),
                    g.Sum(x => x.Quantity),
                    g.Sum(x => x.Returns),
                    g.Sum(x => x.InvoiceCount),
                    g.Sum(x => x.PosCount)))
                .OrderBy(x => x.Date)
                .ToList(),
            _ => points,
        };

    public static IReadOnlyList<PurchaseTrendPointDto> GroupPurchaseTrend(
        IReadOnlyList<PurchaseTrendPointDto> points,
        ReportGroupBy groupBy) =>
        groupBy switch
        {
            ReportGroupBy.Month => points
                .GroupBy(p => new { p.Date.Year, p.Date.Month })
                .Select(g => new PurchaseTrendPointDto(
                    new DateOnly(g.Key.Year, g.Key.Month, 1),
                    g.Sum(x => x.NetPurchases),
                    g.Sum(x => x.Returns),
                    g.Sum(x => x.InvoiceCount)))
                .OrderBy(x => x.Date)
                .ToList(),
            _ => points,
        };

    public static IReadOnlyList<FinancialTrendPointDto> GroupFinancialTrend(
        IReadOnlyList<FinancialTrendPointDto> points,
        ReportGroupBy groupBy) =>
        groupBy switch
        {
            ReportGroupBy.Month => points
                .GroupBy(p => new { p.Date.Year, p.Date.Month })
                .Select(g => new FinancialTrendPointDto(
                    new DateOnly(g.Key.Year, g.Key.Month, 1),
                    g.Sum(x => x.Revenue),
                    g.Sum(x => x.Purchases),
                    g.Sum(x => x.Expenses)))
                .OrderBy(x => x.Date)
                .ToList(),
            _ => points,
        };

    public static IReadOnlyList<InventoryMovementTrendPointDto> GroupInventoryMovementTrend(
        IReadOnlyList<InventoryMovementTrendPointDto> points,
        ReportGroupBy groupBy) =>
        groupBy switch
        {
            ReportGroupBy.Month => points
                .GroupBy(p => new { p.Date.Year, p.Date.Month })
                .Select(g => new InventoryMovementTrendPointDto(
                    new DateOnly(g.Key.Year, g.Key.Month, 1),
                    g.Sum(x => x.NetQuantity),
                    g.Sum(x => x.Inbound),
                    g.Sum(x => x.Outbound),
                    g.Sum(x => x.MovementCount)))
                .OrderBy(x => x.Date)
                .ToList(),
            _ => points,
        };
}
