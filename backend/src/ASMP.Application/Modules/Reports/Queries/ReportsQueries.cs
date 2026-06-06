using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Products.Dtos;
using ASMP.Application.Modules.Reports.Dtos;
using ASMP.Application.Modules.Purchases.Dtos;
using ASMP.Application.Modules.Sales.Dtos;
using ASMP.Domain.Common;
using Microsoft.Extensions.Options;

namespace ASMP.Application.Modules.Reports.Queries;

public sealed record GetDashboardKpisQuery(long? BranchId, DateOnly? From, DateOnly? To)
    : IQuery<Result<DashboardKpisDto>>;

internal sealed class GetDashboardKpisQueryHandler(IReportsDataAccess data, IBranchScopeService branchScope, ICurrentUser user)
    : IQueryHandler<GetDashboardKpisQuery, Result<DashboardKpisDto>>
{
    public async Task<Result<DashboardKpisDto>> HandleAsync(GetDashboardKpisQuery query, CancellationToken ct)
    {
        var branchesResult = await BranchScopeHelper.RequireAsync(branchScope, query.BranchId, ct);
        if (branchesResult.IsFailure) return branchesResult.Error;
        var branches = branchesResult.Value!;
        var (from, to) = ReportDateRange.Default(query.From, query.To);
        return await data.GetDashboardKpisAsync(branches, from, to, ct);
    }
}

public sealed record GetSalesAnalyticsQuery(
    long? BranchId,
    DateOnly? From,
    DateOnly? To,
    int? CategoryId,
    bool OnlyUncategorized,
    string? GroupBy)
    : IQuery<Result<SalesAnalyticsDto>>;

internal sealed class GetSalesAnalyticsQueryHandler(IReportsDataAccess data, IBranchScopeService branchScope, ICurrentUser user)
    : IQueryHandler<GetSalesAnalyticsQuery, Result<SalesAnalyticsDto>>
{
    public async Task<Result<SalesAnalyticsDto>> HandleAsync(GetSalesAnalyticsQuery query, CancellationToken ct)
    {
        var branchesResult = await BranchScopeHelper.RequireAsync(branchScope, query.BranchId, ct);
        if (branchesResult.IsFailure) return branchesResult.Error;
        var branches = branchesResult.Value!;
        var (from, to) = ReportDateRange.Default(query.From, query.To);
        var groupBy = ReportTrendGrouping.Parse(query.GroupBy);
        return await data.GetSalesAnalyticsAsync(branches, from, to, query.CategoryId, query.OnlyUncategorized, groupBy, ct);
    }
}

public sealed record GetPurchaseAnalyticsQuery(
    long? BranchId,
    DateOnly? From,
    DateOnly? To,
    long? SupplierId,
    int? CategoryId,
    bool OnlyUncategorized,
    string? GroupBy)
    : IQuery<Result<PurchaseAnalyticsDto>>;

internal sealed class GetPurchaseAnalyticsQueryHandler(IReportsDataAccess data, IBranchScopeService branchScope, ICurrentUser user)
    : IQueryHandler<GetPurchaseAnalyticsQuery, Result<PurchaseAnalyticsDto>>
{
    public async Task<Result<PurchaseAnalyticsDto>> HandleAsync(GetPurchaseAnalyticsQuery query, CancellationToken ct)
    {
        var branchesResult = await BranchScopeHelper.RequireAsync(branchScope, query.BranchId, ct);
        if (branchesResult.IsFailure) return branchesResult.Error;
        var branches = branchesResult.Value!;
        var (from, to) = ReportDateRange.Default(query.From, query.To);
        var groupBy = ReportTrendGrouping.Parse(query.GroupBy);
        return await data.GetPurchaseAnalyticsAsync(
            branches, from, to, query.SupplierId, query.CategoryId, query.OnlyUncategorized, groupBy, ct);
    }
}

/// <summary>نفس فئات المنتجات في المخزون — متاحة لصلاحية التقارير.</summary>
public sealed record GetReportProductCategoriesQuery() : IQuery<IReadOnlyList<CategoryDto>>;

internal sealed class GetReportProductCategoriesQueryHandler(IInventoryDataAccess inventory)
    : IQueryHandler<GetReportProductCategoriesQuery, IReadOnlyList<CategoryDto>>
{
    public Task<IReadOnlyList<CategoryDto>> HandleAsync(GetReportProductCategoriesQuery query, CancellationToken ct) =>
        inventory.ListCategoriesAsync(ct);
}

public sealed record GetProductCategoryCoverageQuery() : IQuery<ProductCategoryCoverageDto>;

internal sealed class GetProductCategoryCoverageQueryHandler(IReportsDataAccess data)
    : IQueryHandler<GetProductCategoryCoverageQuery, ProductCategoryCoverageDto>
{
    public Task<ProductCategoryCoverageDto> HandleAsync(GetProductCategoryCoverageQuery query, CancellationToken ct) =>
        data.GetProductCategoryCoverageAsync(ct);
}

public sealed record GetInventoryAnalyticsQuery(
    long? BranchId,
    DateOnly? From,
    DateOnly? To,
    int? CategoryId,
    bool OnlyUncategorized,
    string? GroupBy)
    : IQuery<Result<InventoryAnalyticsDto>>;

internal sealed class GetInventoryAnalyticsQueryHandler(IReportsDataAccess data, IBranchScopeService branchScope, ICurrentUser user)
    : IQueryHandler<GetInventoryAnalyticsQuery, Result<InventoryAnalyticsDto>>
{
    public async Task<Result<InventoryAnalyticsDto>> HandleAsync(GetInventoryAnalyticsQuery query, CancellationToken ct)
    {
        var branchesResult = await BranchScopeHelper.RequireAsync(branchScope, query.BranchId, ct);
        if (branchesResult.IsFailure) return branchesResult.Error;
        var branches = branchesResult.Value!;
        var (from, to) = ReportDateRange.Default(query.From, query.To);
        var groupBy = ReportTrendGrouping.Parse(query.GroupBy);
        return await data.GetInventoryAnalyticsAsync(
            branches[0], from, to, query.CategoryId, query.OnlyUncategorized, groupBy, ct);
    }
}

public sealed record GetFinancialAnalyticsQuery(long? BranchId, DateOnly? From, DateOnly? To, string? GroupBy)
    : IQuery<Result<FinancialAnalyticsDto>>;

internal sealed class GetFinancialAnalyticsQueryHandler(
    IReportsDataAccess data,
    IFinancialExportDataAccess financialExport,
    IBranchScopeService branchScope,
    ICurrentUser user)
    : IQueryHandler<GetFinancialAnalyticsQuery, Result<FinancialAnalyticsDto>>
{
    public async Task<Result<FinancialAnalyticsDto>> HandleAsync(GetFinancialAnalyticsQuery query, CancellationToken ct)
    {
        var branchesResult = await BranchScopeHelper.RequireAsync(branchScope, query.BranchId, ct);
        if (branchesResult.IsFailure) return branchesResult.Error;
        var branches = branchesResult.Value!;
        var (from, to) = ReportDateRange.Default(query.From, query.To);
        var groupBy = ReportTrendGrouping.Parse(query.GroupBy);
        var baseResult = await data.GetFinancialAnalyticsAsync(branches, from, to, groupBy, ct);
        var breakdown = await financialExport.BuildPaymentBreakdownAsync(branches, from, to, ct);
        var arAp = await financialExport.GetGlArApBalancesAsync(branches, ct);

        return baseResult with
        {
            PaymentGroups = breakdown.Groups,
            CashRevenue = breakdown.Cash,
            NetworkRevenue = breakdown.Network,
            TransferRevenue = breakdown.Transfer,
            CreditRevenue = breakdown.Credit,
            BnplRevenue = breakdown.Bnpl,
            AccountsReceivable = arAp.AccountsReceivable,
            AccountsPayable = arAp.AccountsPayable,
        };
    }
}

public sealed record GetTechnicianPerformanceQuery(long? BranchId, DateOnly? From, DateOnly? To)
    : IQuery<Result<TechnicianPerformanceDto>>;

internal sealed class GetTechnicianPerformanceQueryHandler(IReportsDataAccess data, IBranchScopeService branchScope, ICurrentUser user)
    : IQueryHandler<GetTechnicianPerformanceQuery, Result<TechnicianPerformanceDto>>
{
    public async Task<Result<TechnicianPerformanceDto>> HandleAsync(GetTechnicianPerformanceQuery query, CancellationToken ct)
    {
        var branchesResult = await BranchScopeHelper.RequireAsync(branchScope, query.BranchId, ct);
        if (branchesResult.IsFailure) return branchesResult.Error;
        var branches = branchesResult.Value!;
        var (from, to) = ReportDateRange.Default(query.From, query.To);
        return await data.GetTechnicianPerformanceAsync(branches, from, to, ct);
    }
}

public sealed record GetProductSalesReportQuery(
    long ProductId,
    long? BranchId,
    DateOnly? From,
    DateOnly? To,
    string? GroupBy)
    : IQuery<Result<ProductReportDto>>;

internal sealed class GetProductSalesReportQueryHandler(IReportsDataAccess data, IBranchScopeService branchScope, ICurrentUser user)
    : IQueryHandler<GetProductSalesReportQuery, Result<ProductReportDto>>
{
    public async Task<Result<ProductReportDto>> HandleAsync(GetProductSalesReportQuery query, CancellationToken ct)
    {
        if (query.ProductId <= 0)
            return Error.Validation("Product.Required", "يجب تحديد المنتج");

        var branchesResult = await BranchScopeHelper.RequireAsync(branchScope, query.BranchId, ct);
        if (branchesResult.IsFailure) return branchesResult.Error;
        var branches = branchesResult.Value!;

        var (from, to) = ReportDateRange.Default(query.From, query.To);
        var groupBy = ReportTrendGrouping.Parse(query.GroupBy);
        var report = await data.GetProductReportAsync(query.ProductId, branches, from, to, groupBy, ct);
        if (report is null)
            return Error.NotFound("Product.NotFound", "المنتج غير موجود");

        return report;
    }
}

public sealed record ExportProductReportQuery(
    long ProductId,
    long? BranchId,
    DateOnly? From,
    DateOnly? To,
    string? GroupBy,
    string Format) : IQuery<Result<ProductExportFileDto>>;

internal sealed class ExportProductReportQueryHandler(
    IReportsDataAccess reportsData,
    IPosDataAccess posData,
    IProductExportBuilder exportBuilder,
    IBranchScopeService branchScope,
    ICurrentUser user,
    IOptions<OrganizationOptions> organizationOptions)
    : IQueryHandler<ExportProductReportQuery, Result<ProductExportFileDto>>
{
    public async Task<Result<ProductExportFileDto>> HandleAsync(ExportProductReportQuery query, CancellationToken ct)
    {
        if (query.ProductId <= 0)
            return Error.Validation("Product.Required", "يجب تحديد المنتج");

        var branchesResult = await BranchScopeHelper.RequireAsync(branchScope, query.BranchId, ct);
        if (branchesResult.IsFailure) return branchesResult.Error;
        var branches = branchesResult.Value!;

        var (from, to) = ReportDateRange.Default(query.From, query.To);
        var groupBy = ReportTrendGrouping.Parse(query.GroupBy);
        var branchId = branches[0];

        var report = await reportsData.GetProductReportAsync(
            query.ProductId, branches, from, to, groupBy, ct);
        if (report is null)
            return Error.NotFound("Product.NotFound", "المنتج غير موجود");

        var branchName = branches.Count == 1
            ? await posData.GetBranchDisplayNameAsync(branchId, ct)
            : "كل الفروع";

        var org = organizationOptions.Value;
        var displayName = ProductDisplayName.Choose(report.Name, report.NameAr);
        var context = new SalesReportExportContextDto(
            org.NameAr,
            org.LogoUrl,
            $"تقرير الصنف — {displayName}",
            user.Username,
            AppDates.NowLocal);

        var package = new ProductReportWorkbookPackageDto(
            report with { BranchName = branchName },
            context,
            groupBy == ReportGroupBy.Month ? "شهري" : "يومي");

        var stamp = from.ToString("yyyyMMdd");
        var skuSafe = report.Sku.Replace('/', '-').Replace('\\', '-');

        if (string.Equals(query.Format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            return new ProductExportFileDto(
                exportBuilder.BuildReportsProductPdfHtml(package),
                "text/html; charset=utf-8",
                $"product-report-{skuSafe}-{stamp}.html");
        }

        return new ProductExportFileDto(
            exportBuilder.BuildReportsProductWorkbook(package),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"product-report-{skuSafe}-{stamp}.xlsx");
    }
}

public sealed record GetBranchAnalyticsQuery(DateOnly? From, DateOnly? To) : IQuery<Result<BranchAnalyticsDto>>;

internal sealed class GetBranchAnalyticsQueryHandler(IReportsDataAccess data, ICurrentUser user)
    : IQueryHandler<GetBranchAnalyticsQuery, Result<BranchAnalyticsDto>>
{
    public async Task<Result<BranchAnalyticsDto>> HandleAsync(GetBranchAnalyticsQuery query, CancellationToken ct)
    {
        if (!user.IsGlobalAdmin)
            return Error.Validation("Branch.AdminOnly", "مقارنة الفروع للمدير العام فقط");
        var (from, to) = ReportDateRange.Default(query.From, query.To);
        return await data.GetBranchAnalyticsAsync(from, to, ct);
    }
}

public sealed record ExportSalesReportQuery(
    long? BranchId,
    DateOnly? From,
    DateOnly? To,
    int? CategoryId,
    bool OnlyUncategorized,
    string? GroupBy,
    string Format) : IQuery<Result<SalesExportFileDto>>;

internal sealed class ExportSalesReportQueryHandler(
    IReportsDataAccess reportsData,
    IPosDataAccess posData,
    ISalesExportDataAccess exportData,
    ISalesExportBuilder exportBuilder,
    IBranchScopeService branchScope,
    ICurrentUser user,
    IOptions<OrganizationOptions> organizationOptions)
    : IQueryHandler<ExportSalesReportQuery, Result<SalesExportFileDto>>
{
    public async Task<Result<SalesExportFileDto>> HandleAsync(ExportSalesReportQuery query, CancellationToken ct)
    {
        var branchesResult = await BranchScopeHelper.RequireAsync(branchScope, query.BranchId, ct);
        if (branchesResult.IsFailure) return branchesResult.Error;
        var branches = branchesResult.Value!;

        var (from, to) = ReportDateRange.Default(query.From, query.To);
        var groupBy = ReportTrendGrouping.Parse(query.GroupBy);

        var branchName = branches.Count == 1
            ? await posData.GetBranchDisplayNameAsync(branches[0], ct)
            : "كل الفروع";

        var bundle = await exportData.LoadFromReportsFiltersAsync(
            branches,
            branchName,
            from,
            to,
            query.CategoryId,
            query.OnlyUncategorized,
            ct);

        var analytics = await reportsData.GetSalesAnalyticsAsync(
            branches,
            from,
            to,
            query.CategoryId,
            query.OnlyUncategorized,
            groupBy,
            ct);

        var activeFilterNote = BuildActiveFilterNote(query, analytics);

        var org = organizationOptions.Value;
        var context = new SalesReportExportContextDto(
            org.NameAr,
            org.LogoUrl,
            "تقرير المبيعات التفصيلي",
            user.Username,
            AppDates.NowLocal);

        var package = new SalesReportWorkbookPackageDto(
            bundle,
            analytics,
            context,
            activeFilterNote,
            groupBy == ReportGroupBy.Month ? "شهري" : "يومي");

        var stamp = from.ToString("yyyyMMdd");
        if (string.Equals(query.Format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            return new SalesExportFileDto(
                exportBuilder.BuildReportsSalesPdfHtml(package),
                "text/html; charset=utf-8",
                $"sales-report-{stamp}.html");
        }

        return new SalesExportFileDto(
            exportBuilder.BuildReportsSalesWorkbook(package),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"sales-report-{stamp}.xlsx");
    }

    private static string? BuildActiveFilterNote(ExportSalesReportQuery query, SalesAnalyticsDto analytics)
    {
        if (query.OnlyUncategorized)
            return "فلتر نشط: منتجات غير مصنفة";
        if (!query.CategoryId.HasValue)
            return null;
        var cat = analytics.SalesByCategory?.FirstOrDefault(c => c.CategoryId == query.CategoryId);
        return cat != null
            ? $"فلتر نشط: فئة {cat.CategoryName}"
            : $"فلتر نشط: فئة #{query.CategoryId}";
    }
}

public sealed record ExportPurchaseReportQuery(
    long? BranchId,
    DateOnly? From,
    DateOnly? To,
    long? SupplierId,
    int? CategoryId,
    bool OnlyUncategorized,
    string? GroupBy,
    string Format) : IQuery<Result<PurchaseExportFileDto>>;

internal sealed class ExportPurchaseReportQueryHandler(
    IReportsDataAccess reportsData,
    IPosDataAccess posData,
    IPurchasesExportDataAccess exportData,
    IPurchasesExportBuilder exportBuilder,
    IBranchScopeService branchScope,
    ICurrentUser user,
    IOptions<OrganizationOptions> organizationOptions)
    : IQueryHandler<ExportPurchaseReportQuery, Result<PurchaseExportFileDto>>
{
    public async Task<Result<PurchaseExportFileDto>> HandleAsync(ExportPurchaseReportQuery query, CancellationToken ct)
    {
        var branchesResult = await BranchScopeHelper.RequireAsync(branchScope, query.BranchId, ct);
        if (branchesResult.IsFailure) return branchesResult.Error;
        var branches = branchesResult.Value!;

        var (from, to) = ReportDateRange.Default(query.From, query.To);
        var groupBy = ReportTrendGrouping.Parse(query.GroupBy);

        var branchName = branches.Count == 1
            ? await posData.GetBranchDisplayNameAsync(branches[0], ct)
            : "كل الفروع";

        var bundle = await exportData.LoadFromReportsFiltersAsync(
            branches,
            branchName,
            from,
            to,
            query.SupplierId,
            query.CategoryId,
            query.OnlyUncategorized,
            ct);

        var analytics = await reportsData.GetPurchaseAnalyticsAsync(
            branches,
            from,
            to,
            query.SupplierId,
            query.CategoryId,
            query.OnlyUncategorized,
            groupBy,
            ct);

        var activeFilterNote = BuildActiveFilterNote(query, analytics);

        var org = organizationOptions.Value;
        var context = new SalesReportExportContextDto(
            org.NameAr,
            org.LogoUrl,
            "تقرير المشتريات التفصيلي",
            user.Username,
            AppDates.NowLocal);

        var package = new PurchaseReportWorkbookPackageDto(
            bundle,
            analytics,
            context,
            activeFilterNote,
            groupBy == ReportGroupBy.Month ? "شهري" : "يومي");

        var stamp = from.ToString("yyyyMMdd");
        if (string.Equals(query.Format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            return new PurchaseExportFileDto(
                exportBuilder.BuildReportsPurchasesPdfHtml(package),
                "text/html; charset=utf-8",
                $"purchases-report-{stamp}.html");
        }

        return new PurchaseExportFileDto(
            exportBuilder.BuildReportsPurchasesWorkbook(package),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"purchases-report-{stamp}.xlsx");
    }

    private static string? BuildActiveFilterNote(ExportPurchaseReportQuery query, PurchaseAnalyticsDto analytics)
    {
        var parts = new List<string>();
        if (query.SupplierId.HasValue)
            parts.Add($"مورد #{query.SupplierId}");
        if (query.OnlyUncategorized)
            parts.Add("منتجات غير مصنفة");
        else if (query.CategoryId.HasValue)
        {
            var cat = analytics.PurchasesByCategory?.FirstOrDefault(c => c.CategoryId == query.CategoryId);
            parts.Add(cat != null ? $"فئة {cat.CategoryName}" : $"فئة #{query.CategoryId}");
        }

        return parts.Count == 0 ? null : "فلتر نشط: " + string.Join(" · ", parts);
    }
}

public sealed record ExportInventoryReportQuery(
    long? BranchId,
    DateOnly? From,
    DateOnly? To,
    int? CategoryId,
    bool OnlyUncategorized,
    string? GroupBy,
    string Format) : IQuery<Result<InventoryExportFileDto>>;

internal sealed class ExportInventoryReportQueryHandler(
    IReportsDataAccess reportsData,
    IPosDataAccess posData,
    IInventoryExportDataAccess exportData,
    IInventoryExportBuilder exportBuilder,
    IBranchScopeService branchScope,
    ICurrentUser user,
    IOptions<OrganizationOptions> organizationOptions)
    : IQueryHandler<ExportInventoryReportQuery, Result<InventoryExportFileDto>>
{
    public async Task<Result<InventoryExportFileDto>> HandleAsync(ExportInventoryReportQuery query, CancellationToken ct)
    {
        var branchesResult = await BranchScopeHelper.RequireAsync(branchScope, query.BranchId, ct);
        if (branchesResult.IsFailure) return branchesResult.Error;
        var branches = branchesResult.Value!;

        var (from, to) = ReportDateRange.Default(query.From, query.To);
        var groupBy = ReportTrendGrouping.Parse(query.GroupBy);
        var branchId = branches[0];

        var branchName = branches.Count == 1
            ? await posData.GetBranchDisplayNameAsync(branchId, ct)
            : "كل الفروع";

        var analytics = await reportsData.GetInventoryAnalyticsAsync(
            branchId, from, to, query.CategoryId, query.OnlyUncategorized, groupBy, ct);

        var ledgerBundle = await exportData.LoadLedgerDetailsAsync(
            branchId, branchName, from, to, query.CategoryId, query.OnlyUncategorized, ct);

        var activeFilterNote = BuildActiveFilterNote(query, analytics);

        var org = organizationOptions.Value;
        var context = new SalesReportExportContextDto(
            org.NameAr,
            org.LogoUrl,
            "تقرير المخزون التفصيلي",
            user.Username,
            AppDates.NowLocal);

        var package = new InventoryReportWorkbookPackageDto(
            analytics,
            ledgerBundle,
            context,
            activeFilterNote,
            groupBy == ReportGroupBy.Month ? "شهري" : "يومي");

        var stamp = from.ToString("yyyyMMdd");
        if (string.Equals(query.Format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            return new InventoryExportFileDto(
                exportBuilder.BuildReportsInventoryPdfHtml(package),
                "text/html; charset=utf-8",
                $"inventory-report-{stamp}.html");
        }

        return new InventoryExportFileDto(
            exportBuilder.BuildReportsInventoryWorkbook(package),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"inventory-report-{stamp}.xlsx");
    }

    private static string? BuildActiveFilterNote(ExportInventoryReportQuery query, InventoryAnalyticsDto analytics)
    {
        if (query.OnlyUncategorized)
            return "فلتر نشط: منتجات غير مصنفة";
        if (!query.CategoryId.HasValue)
            return null;
        var cat = analytics.ValuationByCategory?.FirstOrDefault(c => c.CategoryId == query.CategoryId);
        return cat != null ? $"فلتر نشط: فئة {cat.CategoryName}" : $"فلتر نشط: فئة #{query.CategoryId}";
    }
}

public sealed record ExportFinancialReportQuery(
    long? BranchId,
    DateOnly? From,
    DateOnly? To,
    string? GroupBy,
    string Format) : IQuery<Result<FinancialExportFileDto>>;

internal sealed class ExportFinancialReportQueryHandler(
    IReportsDataAccess reportsData,
    IFinancialExportDataAccess exportData,
    IFinancialExportBuilder exportBuilder,
    IPosDataAccess posData,
    IBranchScopeService branchScope,
    ICurrentUser user,
    IOptions<OrganizationOptions> organizationOptions)
    : IQueryHandler<ExportFinancialReportQuery, Result<FinancialExportFileDto>>
{
    public async Task<Result<FinancialExportFileDto>> HandleAsync(ExportFinancialReportQuery query, CancellationToken ct)
    {
        var branchesResult = await BranchScopeHelper.RequireAsync(branchScope, query.BranchId, ct);
        if (branchesResult.IsFailure) return branchesResult.Error;
        var branches = branchesResult.Value!;

        var (from, to) = ReportDateRange.Default(query.From, query.To);
        var groupBy = ReportTrendGrouping.Parse(query.GroupBy);
        var branchId = branches[0];

        var branchName = branches.Count == 1
            ? await posData.GetBranchDisplayNameAsync(branchId, ct)
            : "كل الفروع";

        var analyticsBase = await reportsData.GetFinancialAnalyticsAsync(branches, from, to, groupBy, ct);
        var breakdown = await exportData.BuildPaymentBreakdownAsync(branches, from, to, ct);
        var arAp = await exportData.GetGlArApBalancesAsync(branches, ct);

        var analytics = analyticsBase with
        {
            PaymentGroups = breakdown.Groups,
            CashRevenue = breakdown.Cash,
            NetworkRevenue = breakdown.Network,
            TransferRevenue = breakdown.Transfer,
            CreditRevenue = breakdown.Credit,
            BnplRevenue = breakdown.Bnpl,
            AccountsReceivable = arAp.AccountsReceivable,
            AccountsPayable = arAp.AccountsPayable,
        };

        var bundle = await exportData.LoadExportBundleAsync(branches, branchName, from, to, ct);

        var org = organizationOptions.Value;
        var context = new SalesReportExportContextDto(
            org.NameAr,
            org.LogoUrl,
            "التقرير المالي التفصيلي",
            user.Username,
            AppDates.NowLocal);

        var package = new FinancialReportWorkbookPackageDto(
            analytics,
            bundle,
            context,
            branchName,
            groupBy == ReportGroupBy.Month ? "شهري" : "يومي");

        var stamp = from.ToString("yyyyMMdd");

        if (string.Equals(query.Format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            return new FinancialExportFileDto(
                exportBuilder.BuildReportsFinancialPdfHtml(package),
                "text/html; charset=utf-8",
                $"financial-report-{stamp}.html");
        }

        return new FinancialExportFileDto(
            exportBuilder.BuildReportsFinancialWorkbook(package),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"financial-report-{stamp}.xlsx");
    }
}

internal static class ReportDateRange
{
    public static (DateOnly From, DateOnly To) Default(DateOnly? from, DateOnly? to)
    {
        var t = DateOnly.FromDateTime(DateTime.UtcNow);
        return (from ?? t.AddDays(-30), to ?? t);
    }
}
