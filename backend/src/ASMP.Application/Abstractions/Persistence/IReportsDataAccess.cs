using ASMP.Application.Common;
using ASMP.Application.Modules.Reports.Dtos;

namespace ASMP.Application.Abstractions.Persistence;

public interface IReportsDataAccess
{
    Task<DashboardKpisDto> GetDashboardKpisAsync(
        IReadOnlyList<long> branchIds,
        DateOnly periodFrom,
        DateOnly periodTo,
        CancellationToken ct);
    Task<SalesAnalyticsDto> GetSalesAnalyticsAsync(
        IReadOnlyList<long> branchIds,
        DateOnly from,
        DateOnly to,
        int? categoryId,
        bool onlyUncategorized,
        ReportGroupBy groupBy,
        CancellationToken ct);

    Task<PurchaseAnalyticsDto> GetPurchaseAnalyticsAsync(
        IReadOnlyList<long> branchIds,
        DateOnly from,
        DateOnly to,
        long? supplierId,
        int? categoryId,
        bool onlyUncategorized,
        ReportGroupBy groupBy,
        CancellationToken ct);

    Task<ProductCategoryCoverageDto> GetProductCategoryCoverageAsync(CancellationToken ct);
    Task<InventoryAnalyticsDto> GetInventoryAnalyticsAsync(
        long branchId,
        DateOnly from,
        DateOnly to,
        int? categoryId,
        bool onlyUncategorized,
        ReportGroupBy groupBy,
        CancellationToken ct);
    Task<FinancialAnalyticsDto> GetFinancialAnalyticsAsync(
        IReadOnlyList<long> branchIds, DateOnly from, DateOnly to, ReportGroupBy groupBy, CancellationToken ct);
    Task<TechnicianPerformanceDto> GetTechnicianPerformanceAsync(IReadOnlyList<long> branchIds, DateOnly from, DateOnly to, CancellationToken ct);
    Task<BranchAnalyticsDto> GetBranchAnalyticsAsync(DateOnly from, DateOnly to, CancellationToken ct);
    Task<ProductReportDto?> GetProductReportAsync(
        long productId,
        IReadOnlyList<long> branchIds,
        DateOnly from,
        DateOnly to,
        ReportGroupBy groupBy,
        CancellationToken ct);

    byte[] BuildSalesCsv(SalesAnalyticsDto data);
}
