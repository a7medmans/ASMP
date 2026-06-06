using System.Text;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Common;
using ASMP.Application.Modules.Reports.Dtos;
using ASMP.Domain.Accounting;
using ASMP.Domain.Customers;
using ASMP.Domain.Inventory;
using ASMP.Domain.Products;
using ASMP.Domain.Purchases;
using ASMP.Domain.Sales;
using ASMP.Domain.Auth;
using ASMP.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Persistence;

internal sealed partial class ReportsDataAccess(AsmpDbContext db) : IReportsDataAccess
{
    private static readonly InvoiceStatus[] PostedSales =
    [
        InvoiceStatus.Posted, InvoiceStatus.PartiallyPaid, InvoiceStatus.Paid, InvoiceStatus.Returned,
    ];

    private static readonly PurchaseInvoiceStatus[] PostedPurchases =
    [
        PurchaseInvoiceStatus.Posted, PurchaseInvoiceStatus.PartiallyPaid, PurchaseInvoiceStatus.Paid,
    ];

    public async Task<DashboardKpisDto> GetDashboardKpisAsync(
        IReadOnlyList<long> branchIds,
        DateOnly periodFrom,
        DateOnly periodTo,
        CancellationToken ct)
    {
        if (branchIds.Count == 0)
            return new DashboardKpisDto(null, null, periodFrom, periodTo, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

        var today = AppDates.Today;

        var branchName = branchIds.Count == 1
            ? await db.Branches.AsNoTracking().Where(b => b.Id == branchIds[0]).Select(b => b.NameAr ?? b.Name).FirstOrDefaultAsync(ct)
            : "كل الفروع";

        var todaySales = await db.SalesInvoices.AsNoTracking()
            .Where(i => branchIds.Contains(i.BranchId) && i.InvoiceDate == today && PostedSales.Contains(i.Status))
            .SumAsync(i => i.GrandTotal, ct);

        var periodSales = await db.SalesInvoices.AsNoTracking()
            .Where(i => branchIds.Contains(i.BranchId)
                        && i.InvoiceDate >= periodFrom && i.InvoiceDate <= periodTo
                        && PostedSales.Contains(i.Status))
            .SumAsync(i => i.GrandTotal, ct);

        var periodInvoices = await db.SalesInvoices.AsNoTracking()
            .CountAsync(i => branchIds.Contains(i.BranchId)
                             && i.InvoiceDate >= periodFrom && i.InvoiceDate <= periodTo
                             && PostedSales.Contains(i.Status), ct);

        var periodPurchases = await db.PurchaseInvoices.AsNoTracking()
            .Where(i => branchIds.Contains(i.BranchId)
                        && i.InvoiceDate >= periodFrom && i.InvoiceDate <= periodTo
                        && PostedPurchases.Contains(i.Status))
            .SumAsync(i => i.GrandTotal, ct);

        var periodReturns = await db.Set<SalesReturn>().AsNoTracking()
            .Where(r => branchIds.Contains(r.BranchId)
                        && r.ReturnDate >= periodFrom && r.ReturnDate <= periodTo
                        && r.Status == ReturnStatus.Posted)
            .SumAsync(r => r.GrandTotal, ct);

        var stocks = await (
            from s in db.InventoryStocks.AsNoTracking()
            join p in db.Products.AsNoTracking() on s.ProductId equals p.Id
            where branchIds.Contains(s.BranchId) && !p.IsDeleted && p.IsStockTracked
            select new { s.QuantityOnHand, s.WeightedAvgCost, p.MinStockLevel }
        ).ToListAsync(ct);

        var customerCount = await db.Customers.AsNoTracking().CountAsync(c => !c.IsDeleted, ct);

        var cogsPeriod = await (
            from l in db.SalesInvoiceLines.AsNoTracking()
            join i in db.SalesInvoices.AsNoTracking() on l.InvoiceId equals i.Id
            where branchIds.Contains(i.BranchId)
                  && i.InvoiceDate >= periodFrom && i.InvoiceDate <= periodTo
                  && PostedSales.Contains(i.Status)
            select l.CostAmount ?? 0
        ).SumAsync(ct);

        var arAccount = await db.ChartOfAccounts.AsNoTracking()
            .Where(a => a.AccountCode == "1200").Select(a => a.Id).FirstOrDefaultAsync(ct);
        var apAccount = await db.ChartOfAccounts.AsNoTracking()
            .Where(a => a.AccountCode == "2100").Select(a => a.Id).FirstOrDefaultAsync(ct);

        decimal ar = 0, ap = 0;
        if (arAccount > 0)
        {
            ar = await db.JournalEntryLines.AsNoTracking()
                .Where(l => l.AccountId == arAccount && branchIds.Contains(l.JournalEntry.BranchId)
                    && l.JournalEntry.Status == JournalEntryStatus.Posted)
                .SumAsync(l => l.DebitAmount - l.CreditAmount, ct);
        }
        if (apAccount > 0)
        {
            ap = await db.JournalEntryLines.AsNoTracking()
                .Where(l => l.AccountId == apAccount && branchIds.Contains(l.JournalEntry.BranchId)
                    && l.JournalEntry.Status == JournalEntryStatus.Posted)
                .SumAsync(l => l.CreditAmount - l.DebitAmount, ct);
        }

        var grossProfit = periodSales - periodReturns - cogsPeriod;

        return new DashboardKpisDto(
            branchIds.Count == 1 ? branchIds[0] : null,
            branchName,
            periodFrom,
            periodTo,
            todaySales,
            periodSales,
            periodInvoices,
            periodPurchases,
            stocks.Sum(x => x.QuantityOnHand * x.WeightedAvgCost),
            stocks.Count(x => x.QuantityOnHand < x.MinStockLevel),
            customerCount,
            periodReturns,
            grossProfit,
            ar,
            ap);
    }

    public async Task<ProductCategoryCoverageDto> GetProductCategoryCoverageAsync(CancellationToken ct)
    {
        var active = await db.Products.AsNoTracking()
            .Where(p => !p.IsDeleted && p.IsActive)
            .Select(p => p.CategoryId)
            .ToListAsync(ct);

        var uncategorized = active.Count(id => !id.HasValue);
        return new ProductCategoryCoverageDto(active.Count, uncategorized, active.Count - uncategorized);
    }

    public async Task<SalesAnalyticsDto> GetSalesAnalyticsAsync(
        IReadOnlyList<long> branchIds,
        DateOnly dateFrom,
        DateOnly dateTo,
        int? categoryId,
        bool onlyUncategorized,
        ReportGroupBy groupBy,
        CancellationToken ct)
    {
        var branchId = branchIds[0];
        var categoryFilterActive = categoryId.HasValue || onlyUncategorized;

        var salesByCategory = await GetSalesByCategoryAsync(branchIds, dateFrom, dateTo, ct);

        List<SalesTrendPointDto> trendPoints;
        if (!categoryFilterActive)
        {
            var trend = await db.SalesInvoices.AsNoTracking()
                .Where(i => branchIds.Contains(i.BranchId) && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo && PostedSales.Contains(i.Status))
                .GroupBy(i => i.InvoiceDate)
                .Select(g => new
                {
                    Date = g.Key,
                    Net = g.Sum(x => x.GrandTotal),
                    Count = g.Count(),
                    Pos = g.Count(x => x.InvoiceType == InvoiceType.Pos),
                })
                .ToListAsync(ct);

            var returnsByDate = await db.Set<SalesReturn>().AsNoTracking()
                .Where(r => branchIds.Contains(r.BranchId) && r.ReturnDate >= dateFrom && r.ReturnDate <= dateTo && r.Status == ReturnStatus.Posted)
                .GroupBy(r => r.ReturnDate)
                .Select(g => new { Date = g.Key, Total = g.Sum(x => x.GrandTotal) })
                .ToDictionaryAsync(x => x.Date, x => x.Total, ct);

            trendPoints = trend.Select(t =>
            {
                returnsByDate.TryGetValue(t.Date, out var ret);
                return new SalesTrendPointDto(t.Date, t.Net, ret, t.Count, t.Pos);
            }).OrderBy(x => x.Date).ToList();
        }
        else
        {
            var lineTrend = await (
                from l in db.SalesInvoiceLines.AsNoTracking()
                join i in db.SalesInvoices.AsNoTracking() on l.InvoiceId equals i.Id
                join p in db.Products.AsNoTracking() on l.ProductId equals p.Id into pj
                from p in pj.DefaultIfEmpty()
                where branchIds.Contains(i.BranchId)
                      && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                      && PostedSales.Contains(i.Status)
                      && (onlyUncategorized
                          ? !l.ProductId.HasValue || p == null || !p.CategoryId.HasValue
                          : p != null && p.CategoryId == categoryId)
                group new { l, i } by i.InvoiceDate into g
                select new
                {
                    Date = g.Key,
                    Net = g.Sum(x => x.l.LineTotal),
                    Count = g.Select(x => x.i.Id).Distinct().Count(),
                    Pos = g.Count(x => x.i.InvoiceType == InvoiceType.Pos),
                }
            ).ToListAsync(ct);

            trendPoints = lineTrend
                .Select(t => new SalesTrendPointDto(t.Date, t.Net, 0, t.Count, t.Pos))
                .OrderBy(x => x.Date)
                .ToList();
        }

        var topProductsRaw = await (
            from l in db.SalesInvoiceLines.AsNoTracking()
            join i in db.SalesInvoices.AsNoTracking() on l.InvoiceId equals i.Id
            join p in db.Products.AsNoTracking() on l.ProductId equals p.Id into pj
            from p in pj.DefaultIfEmpty()
            where branchIds.Contains(i.BranchId) && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo && PostedSales.Contains(i.Status)
                  && (!categoryFilterActive
                      || (onlyUncategorized
                          ? !l.ProductId.HasValue || p == null || !p.CategoryId.HasValue
                          : p != null && p.CategoryId == categoryId))
            group new { l, p } by l.ProductId into g
            orderby g.Sum(x => x.l.LineTotal) descending
            select new
            {
                ProductId = g.Key,
                Name = g.Where(x => x.p != null).Select(x => x.p!.Name).FirstOrDefault(),
                NameAr = g.Where(x => x.p != null).Select(x => x.p!.NameAr).FirstOrDefault(),
                Description = g.Select(x => x.l.Description).First(),
                Quantity = g.Sum(x => x.l.Quantity),
                Revenue = g.Sum(x => x.l.LineTotal),
            }
        ).Take(10).ToListAsync(ct);

        var topProducts = topProductsRaw
            .Select(x => new TopProductSalesDto(
                x.ProductId,
                x.ProductId.HasValue ? ProductDisplayName.Choose(x.Name, x.NameAr) : x.Description,
                x.Quantity,
                x.Revenue))
            .ToList();

        // Stage 0: standardize payment grouping (cash/bank/bnpl) using immediate payments at sale time,
        // and compute on-account (credit) from the invoice's unpaid portion on the invoice date.
        var immediatePayments = await (
            from p in db.Payments.AsNoTracking()
            join a in db.Set<PaymentAllocation>().AsNoTracking() on p.Id equals a.PaymentId
            join i in db.SalesInvoices.AsNoTracking() on a.DocumentId equals i.Id
            join m in db.PaymentMethods.AsNoTracking() on p.PaymentMethodId equals m.Id
            where p.PaymentType == PaymentType.CustomerReceipt
                  && a.DocumentType == "sales_invoice"
                  && branchIds.Contains(i.BranchId)
                  && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                  && PostedSales.Contains(i.Status)
                  && p.PaymentDate == i.InvoiceDate
            group new { p, m, a } by new { p.PaymentMethodId, m.Name, m.NameAr, m.Code } into g
            select new
            {
                MethodId = g.Key.PaymentMethodId,
                MethodName = g.Key.NameAr ?? g.Key.Name,
                Code = g.Key.Code,
                Amount = g.Sum(x => x.a.AllocatedAmount),
                Count = g.Count(),
            }
        ).ToListAsync(ct);

        var payments = immediatePayments
            .OrderByDescending(x => x.Amount)
            .Select(x => new PaymentMethodBreakdownDto((byte)x.MethodId, x.MethodName, x.Amount, x.Count))
            .ToList();

        var creditAmount = await db.SalesInvoices.AsNoTracking()
            .Where(i => branchIds.Contains(i.BranchId)
                        && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                        && PostedSales.Contains(i.Status))
            .SumAsync(i => i.GrandTotal - i.PaidAmount, ct);

        var paymentGroups = immediatePayments
            .GroupBy(x => PaymentMethodSettlement.Resolve(x.Code))
            .Select(g => new PaymentGroupBreakdownDto(
                (byte)g.Key,
                g.Key.ToString(),
                PaymentGroupNameAr(g.Key),
                g.Sum(x => x.Amount),
                g.Sum(x => x.Count)))
            .ToList();

        if (creditAmount > 0.01m)
        {
            paymentGroups.Add(new PaymentGroupBreakdownDto(
                (byte)PaymentSettlementKind.OnAccount,
                PaymentSettlementKind.OnAccount.ToString(),
                PaymentGroupNameAr(PaymentSettlementKind.OnAccount),
                creditAmount,
                0));
        }

        paymentGroups = paymentGroups
            .OrderBy(x => x.Kind)
            .ToList();

        var totalNet = trendPoints.Sum(t => t.NetSales);

        decimal totalReturns;
        if (categoryFilterActive)
            totalReturns = 0;
        else
        {
            totalReturns = await db.Set<SalesReturn>().AsNoTracking()
                .Where(r => branchIds.Contains(r.BranchId) && r.ReturnDate >= dateFrom && r.ReturnDate <= dateTo && r.Status == ReturnStatus.Posted)
                .SumAsync(r => r.GrandTotal, ct);
        }

        var totalInvoices = trendPoints.Sum(t => t.InvoiceCount);

        trendPoints = ReportTrendAggregator.GroupSalesTrend(trendPoints, groupBy).ToList();

        return new SalesAnalyticsDto(
            dateFrom, dateTo, branchId, trendPoints, topProducts, payments,
            totalNet, totalReturns, totalInvoices, paymentGroups, salesByCategory,
            categoryId, onlyUncategorized);
    }

    public async Task<PurchaseAnalyticsDto> GetPurchaseAnalyticsAsync(
        IReadOnlyList<long> branchIds,
        DateOnly dateFrom,
        DateOnly dateTo,
        long? supplierId,
        int? categoryId,
        bool onlyUncategorized,
        ReportGroupBy groupBy,
        CancellationToken ct)
    {
        var branchId = branchIds[0];
        var categoryFilterActive = categoryId.HasValue || onlyUncategorized;
        var purchasesByCategory = await GetPurchasesByCategoryAsync(branchIds, dateFrom, dateTo, supplierId, ct);

        List<PurchaseTrendPointDto> trendPoints;
        if (!categoryFilterActive && !supplierId.HasValue)
        {
            var trend = await db.PurchaseInvoices.AsNoTracking()
                .Where(i => branchIds.Contains(i.BranchId)
                            && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                            && PostedPurchases.Contains(i.Status))
                .GroupBy(i => i.InvoiceDate)
                .Select(g => new
                {
                    Date = g.Key,
                    Net = g.Sum(x => x.GrandTotal),
                    Count = g.Count(),
                })
                .ToListAsync(ct);

            var returnsByDate = await db.PurchaseReturns.AsNoTracking()
                .Where(r => branchIds.Contains(r.BranchId)
                            && r.ReturnDate >= dateFrom && r.ReturnDate <= dateTo)
                .GroupBy(r => r.ReturnDate)
                .Select(g => new { Date = g.Key, Total = g.Sum(x => x.GrandTotal) })
                .ToDictionaryAsync(x => x.Date, x => x.Total, ct);

            trendPoints = trend.Select(t =>
            {
                returnsByDate.TryGetValue(t.Date, out var ret);
                return new PurchaseTrendPointDto(t.Date, t.Net, ret, t.Count);
            }).OrderBy(x => x.Date).ToList();
        }
        else
        {
            var lineTrend = await (
                from l in db.PurchaseInvoiceLines.AsNoTracking()
                join i in db.PurchaseInvoices.AsNoTracking() on l.InvoiceId equals i.Id
                join p in db.Products.AsNoTracking() on l.ProductId equals p.Id
                where branchIds.Contains(i.BranchId)
                      && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                      && PostedPurchases.Contains(i.Status)
                      && (!supplierId.HasValue || i.SupplierId == supplierId)
                      && (!categoryFilterActive
                          || (onlyUncategorized
                              ? !p.CategoryId.HasValue
                              : p.CategoryId == categoryId))
                group new { l, i } by i.InvoiceDate into g
                select new
                {
                    Date = g.Key,
                    Net = g.Sum(x => x.l.LineTotal),
                    Count = g.Select(x => x.i.Id).Distinct().Count(),
                }
            ).ToListAsync(ct);

            trendPoints = lineTrend
                .Select(t => new PurchaseTrendPointDto(t.Date, t.Net, 0, t.Count))
                .OrderBy(x => x.Date)
                .ToList();
        }

        var topProductsRaw = await (
            from l in db.PurchaseInvoiceLines.AsNoTracking()
            join i in db.PurchaseInvoices.AsNoTracking() on l.InvoiceId equals i.Id
            join p in db.Products.AsNoTracking() on l.ProductId equals p.Id
            where branchIds.Contains(i.BranchId)
                  && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                  && PostedPurchases.Contains(i.Status)
                  && (!supplierId.HasValue || i.SupplierId == supplierId)
                  && (!categoryFilterActive
                      || (onlyUncategorized ? !p.CategoryId.HasValue : p.CategoryId == categoryId))
            group new { l, p } by l.ProductId into g
            orderby g.Sum(x => x.l.LineTotal) descending
            select new
            {
                ProductId = g.Key,
                Name = g.Select(x => x.p.Name).First(),
                NameAr = g.Select(x => x.p.NameAr).First(),
                Quantity = g.Sum(x => x.l.Quantity),
                Spend = g.Sum(x => x.l.LineTotal),
            }
        ).Take(10).ToListAsync(ct);

        var topProducts = topProductsRaw
            .Select(x => new TopProductPurchaseDto(
                x.ProductId,
                ProductDisplayName.Choose(x.Name, x.NameAr),
                x.Quantity,
                x.Spend))
            .ToList();

        var topSuppliersRaw = await (
            from i in db.PurchaseInvoices.AsNoTracking()
            join s in db.Suppliers.AsNoTracking() on i.SupplierId equals s.Id
            where branchIds.Contains(i.BranchId)
                  && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                  && PostedPurchases.Contains(i.Status)
                  && (!supplierId.HasValue || i.SupplierId == supplierId)
            group i by new { i.SupplierId, s.Name, s.NameAr } into g
            orderby g.Sum(x => x.GrandTotal) descending
            select new
            {
                g.Key.SupplierId,
                g.Key.Name,
                g.Key.NameAr,
                Spend = g.Sum(x => x.GrandTotal),
                InvoiceCount = g.Count(),
            }
        ).Take(10).ToListAsync(ct);

        var topSuppliers = topSuppliersRaw
            .Select(x => new TopSupplierPurchaseDto(
                x.SupplierId,
                ProductDisplayName.Choose(x.Name, x.NameAr),
                x.Spend,
                x.InvoiceCount))
            .ToList();

        var payments = await (
            from p in db.Payments.AsNoTracking()
            join a in db.Set<PaymentAllocation>().AsNoTracking() on p.Id equals a.PaymentId
            join i in db.PurchaseInvoices.AsNoTracking() on a.DocumentId equals i.Id
            join m in db.PaymentMethods.AsNoTracking() on p.PaymentMethodId equals m.Id
            where p.PaymentType == PaymentType.SupplierPayment
                  && a.DocumentType == "purchase_invoice"
                  && branchIds.Contains(i.BranchId)
                  && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                  && PostedPurchases.Contains(i.Status)
                  && (!supplierId.HasValue || i.SupplierId == supplierId)
            group new { p, m, a } by new { p.PaymentMethodId, m.Name, m.NameAr } into g
            select new PaymentMethodBreakdownDto(
                (byte)g.Key.PaymentMethodId,
                g.Key.NameAr ?? g.Key.Name,
                g.Sum(x => x.a.AllocatedAmount),
                g.Count())
        ).ToListAsync(ct);

        payments = payments.OrderByDescending(x => x.Amount).ToList();

        var totalNet = trendPoints.Sum(t => t.NetPurchases);
        decimal totalReturns;
        if (categoryFilterActive || supplierId.HasValue)
            totalReturns = 0;
        else
        {
            totalReturns = await db.PurchaseReturns.AsNoTracking()
                .Where(r => branchIds.Contains(r.BranchId)
                            && r.ReturnDate >= dateFrom && r.ReturnDate <= dateTo)
                .SumAsync(r => r.GrandTotal, ct);
        }

        var totalInvoices = trendPoints.Sum(t => t.InvoiceCount);
        trendPoints = ReportTrendAggregator.GroupPurchaseTrend(trendPoints, groupBy).ToList();

        return new PurchaseAnalyticsDto(
            dateFrom,
            dateTo,
            branchId,
            trendPoints,
            topProducts,
            topSuppliers,
            payments,
            totalNet,
            totalReturns,
            totalInvoices,
            purchasesByCategory,
            supplierId,
            categoryId,
            onlyUncategorized);
    }

    private async Task<IReadOnlyList<CategoryPurchaseBreakdownDto>> GetPurchasesByCategoryAsync(
        IReadOnlyList<long> branchIds,
        DateOnly dateFrom,
        DateOnly dateTo,
        long? supplierId,
        CancellationToken ct)
    {
        var lines = await (
            from l in db.PurchaseInvoiceLines.AsNoTracking()
            join i in db.PurchaseInvoices.AsNoTracking() on l.InvoiceId equals i.Id
            join p in db.Products.AsNoTracking() on l.ProductId equals p.Id
            join c in db.Categories.AsNoTracking() on p.CategoryId equals c.Id into cj
            from c in cj.DefaultIfEmpty()
            where branchIds.Contains(i.BranchId)
                  && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                  && PostedPurchases.Contains(i.Status)
                  && (!supplierId.HasValue || i.SupplierId == supplierId)
            select new
            {
                CategoryId = p.CategoryId,
                CategoryCode = c != null ? c.Code : "—",
                CategoryName = c != null ? c.Name : null,
                CategoryNameAr = c != null ? c.NameAr : null,
                l.Quantity,
                l.LineTotal,
            }
        ).ToListAsync(ct);

        return lines
            .GroupBy(x => new { x.CategoryId, x.CategoryCode, x.CategoryName, x.CategoryNameAr })
            .Select(g => new CategoryPurchaseBreakdownDto(
                g.Key.CategoryId,
                g.Key.CategoryCode,
                g.Key.CategoryName != null
                    ? ProductDisplayName.Choose(g.Key.CategoryName, g.Key.CategoryNameAr)
                    : "غير مصنف",
                g.Sum(x => x.LineTotal),
                g.Sum(x => x.Quantity),
                g.Count()))
            .OrderByDescending(x => x.Spend)
            .ToList();
    }

    private async Task<IReadOnlyList<CategorySalesBreakdownDto>> GetSalesByCategoryAsync(
        IReadOnlyList<long> branchIds,
        DateOnly dateFrom,
        DateOnly dateTo,
        CancellationToken ct)
    {
        var lines = await (
            from l in db.SalesInvoiceLines.AsNoTracking()
            join i in db.SalesInvoices.AsNoTracking() on l.InvoiceId equals i.Id
            join p in db.Products.AsNoTracking() on l.ProductId equals p.Id into pj
            from p in pj.DefaultIfEmpty()
            join c in db.Categories.AsNoTracking() on p.CategoryId equals c.Id into cj
            from c in cj.DefaultIfEmpty()
            where branchIds.Contains(i.BranchId)
                  && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                  && PostedSales.Contains(i.Status)
            select new
            {
                l.ProductId,
                CategoryId = p != null ? p.CategoryId : (int?)null,
                CategoryCode = c != null ? c.Code : ProductCategoryReporting.UncategorizedCode,
                CategoryNameAr = c != null ? c.NameAr : null,
                CategoryName = c != null ? c.Name : null,
                l.LineTotal,
                l.Quantity,
            }
        ).ToListAsync(ct);

        return lines
            .GroupBy(x => new
            {
                CategoryId = ProductCategoryReporting.IsUncategorized(x.CategoryId, x.ProductId) ? (int?)null : x.CategoryId,
                CategoryCode = ProductCategoryReporting.IsUncategorized(x.CategoryId, x.ProductId)
                    ? ProductCategoryReporting.UncategorizedCode
                    : x.CategoryCode,
                CategoryName = ProductCategoryReporting.ResolveDisplayName(
                    ProductCategoryReporting.IsUncategorized(x.CategoryId, x.ProductId) ? null : x.CategoryId,
                    x.CategoryNameAr,
                    x.CategoryName),
            })
            .Select(g => new CategorySalesBreakdownDto(
                g.Key.CategoryId,
                g.Key.CategoryCode,
                g.Key.CategoryName,
                g.Sum(x => x.LineTotal),
                g.Sum(x => x.Quantity),
                g.Count()))
            .OrderByDescending(x => x.Revenue)
            .ToList();
    }

    private static string PaymentGroupNameAr(PaymentSettlementKind kind) =>
        kind switch
        {
            PaymentSettlementKind.ImmediateCash => "كاش",
            PaymentSettlementKind.ImmediateBank => "بنك",
            PaymentSettlementKind.OnAccount => "آجل",
            PaymentSettlementKind.BnplPlatform => "تابي/تمارا",
            _ => "بنك",
        };

    public async Task<InventoryAnalyticsDto> GetInventoryAnalyticsAsync(
        long branchId,
        DateOnly dateFrom,
        DateOnly dateTo,
        int? categoryId,
        bool onlyUncategorized,
        ReportGroupBy groupBy,
        CancellationToken ct)
    {
        var categoryFilterActive = categoryId.HasValue || onlyUncategorized;

        var stocksRaw = await (
            from s in db.InventoryStocks.AsNoTracking()
            join p in db.Products.AsNoTracking() on s.ProductId equals p.Id
            join c in db.Categories.AsNoTracking() on p.CategoryId equals c.Id into cj
            from c in cj.DefaultIfEmpty()
            where s.BranchId == branchId && !p.IsDeleted && p.IsStockTracked
                  && (!categoryFilterActive
                      || (onlyUncategorized ? !p.CategoryId.HasValue : p.CategoryId == categoryId))
            select new
            {
                p.Id,
                p.Sku,
                p.Name,
                p.NameAr,
                p.UnitOfMeasure,
                CategoryName = c != null ? c.Name : null,
                CategoryNameAr = c != null ? c.NameAr : null,
                CategoryId = p.CategoryId,
                CategoryCode = c != null ? c.Code : "—",
                s.QuantityOnHand,
                s.WeightedAvgCost,
                p.MinStockLevel,
            }
        ).ToListAsync(ct);

        var stockRows = stocksRaw
            .Select(s =>
            {
                var value = s.QuantityOnHand * s.WeightedAvgCost;
                var shortage = s.MinStockLevel > 0 && s.QuantityOnHand < s.MinStockLevel
                    ? s.MinStockLevel - s.QuantityOnHand
                    : 0m;
                return new InventoryStockRowDto(
                    s.Id,
                    s.Sku,
                    ProductDisplayName.Choose(s.Name, s.NameAr),
                    s.CategoryId.HasValue
                        ? ProductDisplayName.Choose(s.CategoryName, s.CategoryNameAr)
                        : null,
                    s.UnitOfMeasure,
                    s.QuantityOnHand,
                    s.WeightedAvgCost,
                    value,
                    s.MinStockLevel,
                    shortage,
                    InventoryTransactionLabels.StockStatusLabel(s.QuantityOnHand, s.MinStockLevel));
            })
            .OrderByDescending(r => r.StockValue)
            .ToList();

        var lowStockRows = stockRows
            .Where(r => r.StatusLabel is "منخفض المخزون" or "نفد المخزون")
            .OrderByDescending(r => r.ShortageQuantity)
            .ThenBy(r => r.ProductName)
            .ToList();

        var valuationByCategory = stocksRaw
            .GroupBy(s => new { s.CategoryId, s.CategoryCode, s.CategoryName, s.CategoryNameAr })
            .Select(g => new CategoryInventoryValuationDto(
                g.Key.CategoryId,
                g.Key.CategoryCode,
                g.Key.CategoryId.HasValue
                    ? ProductDisplayName.Choose(g.Key.CategoryName, g.Key.CategoryNameAr)
                    : "غير مصنف",
                g.Sum(x => x.QuantityOnHand),
                g.Sum(x => x.QuantityOnHand * x.WeightedAvgCost),
                g.Count()))
            .OrderByDescending(x => x.TotalValue)
            .ToList();

        var topByValue = stockRows
            .Take(10)
            .Select(r => new TopStockValueDto(r.ProductId, r.Sku, r.ProductName, r.QuantityOnHand, r.StockValue))
            .ToList();

        var fromDt = dateFrom.ToDateTime(TimeOnly.MinValue);
        var toDt = dateTo.ToDateTime(TimeOnly.MaxValue);

        var ledgerQuery =
            from e in db.InventoryLedger.AsNoTracking()
            join p in db.Products.AsNoTracking() on e.ProductId equals p.Id
            where e.BranchId == branchId && e.OccurredAt >= fromDt && e.OccurredAt <= toDt
                  && (!categoryFilterActive
                      || (onlyUncategorized ? !p.CategoryId.HasValue : p.CategoryId == categoryId))
            select e;

        var movementsRaw = await ledgerQuery
            .GroupBy(e => e.TransactionType)
            .Select(g => new
            {
                TypeId = (byte)g.Key,
                Count = g.Count(),
                QuantityDelta = g.Sum(x => x.QuantityDelta),
            })
            .ToListAsync(ct);

        var movements = movementsRaw
            .Select(m => new InventoryMovementSummaryDto(
                m.TypeId,
                InventoryTransactionLabels.MovementLabel(m.TypeId),
                m.Count,
                m.QuantityDelta))
            .OrderByDescending(m => Math.Abs(m.QuantityDelta))
            .ToList();

        var periodMovementCount = movements.Sum(m => m.Count);
        var periodNet = movements.Sum(m => m.QuantityDelta);
        var periodInbound = movements.Where(m => m.QuantityDelta > 0).Sum(m => m.QuantityDelta);
        var periodOutbound = Math.Abs(movements.Where(m => m.QuantityDelta < 0).Sum(m => m.QuantityDelta));

        var trendRaw = await ledgerQuery
            .GroupBy(e => DateOnly.FromDateTime(e.OccurredAt))
            .Select(g => new
            {
                Date = g.Key,
                Net = g.Sum(x => x.QuantityDelta),
                Inbound = g.Sum(x => x.QuantityDelta > 0 ? x.QuantityDelta : 0m),
                Outbound = g.Sum(x => x.QuantityDelta < 0 ? -x.QuantityDelta : 0m),
                Count = g.Count(),
            })
            .OrderBy(x => x.Date)
            .ToListAsync(ct);

        var trendPoints = trendRaw
            .Select(t => new InventoryMovementTrendPointDto(
                t.Date, t.Net, t.Inbound, t.Outbound, t.Count))
            .ToList();

        var movementTrend = ReportTrendAggregator.GroupInventoryMovementTrend(trendPoints, groupBy).ToList();

        return new InventoryAnalyticsDto(
            dateFrom,
            dateTo,
            branchId,
            stockRows.Count,
            stockRows.Sum(s => s.QuantityOnHand),
            stockRows.Sum(s => s.StockValue),
            lowStockRows.Count(r => r.StatusLabel == "منخفض المخزون"),
            lowStockRows.Count(r => r.StatusLabel == "نفد المخزون"),
            periodMovementCount,
            periodNet,
            periodInbound,
            periodOutbound,
            movements,
            movementTrend,
            stockRows,
            lowStockRows,
            valuationByCategory,
            topByValue,
            categoryId,
            onlyUncategorized);
    }

    public async Task<FinancialAnalyticsDto> GetFinancialAnalyticsAsync(
        IReadOnlyList<long> branchIds, DateOnly dateFrom, DateOnly dateTo, ReportGroupBy groupBy, CancellationToken ct)
    {
        var branchId = branchIds[0];

        var salesByDate = await db.SalesInvoices.AsNoTracking()
            .Where(i => branchIds.Contains(i.BranchId) && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo && PostedSales.Contains(i.Status))
            .GroupBy(i => i.InvoiceDate)
            .Select(g => new { Date = g.Key, Total = g.Sum(x => x.GrandTotal) })
            .ToDictionaryAsync(x => x.Date, x => x.Total, ct);

        var purchasesByDate = await db.PurchaseInvoices.AsNoTracking()
            .Where(i => branchIds.Contains(i.BranchId) && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo && PostedPurchases.Contains(i.Status))
            .GroupBy(i => i.InvoiceDate)
            .Select(g => new { Date = g.Key, Total = g.Sum(x => x.GrandTotal) })
            .ToDictionaryAsync(x => x.Date, x => x.Total, ct);

        var expensesByDate = await db.Expenses.AsNoTracking()
            .Where(e => branchIds.Contains(e.BranchId) && e.ExpenseDate >= dateFrom && e.ExpenseDate <= dateTo && e.Status == ExpenseStatus.Posted)
            .GroupBy(e => e.ExpenseDate)
            .Select(g => new { Date = g.Key, Total = g.Sum(x => x.Amount + x.TaxAmount) })
            .ToDictionaryAsync(x => x.Date, x => x.Total, ct);

        var allDates = salesByDate.Keys
            .Union(purchasesByDate.Keys)
            .Union(expensesByDate.Keys)
            .OrderBy(d => d)
            .ToList();

        var trend = allDates.Select(d => new FinancialTrendPointDto(
            d,
            salesByDate.GetValueOrDefault(d),
            purchasesByDate.GetValueOrDefault(d),
            expensesByDate.GetValueOrDefault(d))).ToList();

        var salesRevenue = salesByDate.Values.Sum();
        var salesReturns = await db.Set<SalesReturn>().AsNoTracking()
            .Where(r => branchIds.Contains(r.BranchId) && r.ReturnDate >= dateFrom && r.ReturnDate <= dateTo && r.Status == ReturnStatus.Posted)
            .SumAsync(r => r.GrandTotal, ct);
        var purchaseSpend = purchasesByDate.Values.Sum();
        var operatingExpenses = expensesByDate.Values.Sum();

        var cogs = await (
            from l in db.SalesInvoiceLines.AsNoTracking()
            join i in db.SalesInvoices.AsNoTracking() on l.InvoiceId equals i.Id
            where branchIds.Contains(i.BranchId) && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo && PostedSales.Contains(i.Status)
            select l.CostAmount ?? 0
        ).SumAsync(ct);

        var grossProfit = salesRevenue - salesReturns - cogs;
        var netProfit = salesRevenue - salesReturns - cogs - operatingExpenses;

        trend = ReportTrendAggregator.GroupFinancialTrend(trend, groupBy).ToList();

        return new FinancialAnalyticsDto(
            dateFrom, dateTo, branchId,
            salesRevenue, salesReturns, purchaseSpend, operatingExpenses,
            grossProfit, netProfit, trend,
            CostOfGoodsSold: cogs);
    }

    public async Task<TechnicianPerformanceDto> GetTechnicianPerformanceAsync(
        IReadOnlyList<long> branchIds, DateOnly dateFrom, DateOnly dateTo, CancellationToken ct)
    {
        var technicianRoleId = await db.Roles.AsNoTracking()
            .Where(r => r.Name == SystemRoles.Technician)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(ct);

        var technicianUserIds = technicianRoleId == 0
            ? new List<long>()
            : await db.UserRoles.AsNoTracking()
                .Where(ur => ur.RoleId == technicianRoleId)
                .Select(ur => ur.UserId)
                .ToListAsync(ct);

        var salesByUser = await db.SalesInvoices.AsNoTracking()
            .Where(i => branchIds.Contains(i.BranchId) && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                && PostedSales.Contains(i.Status) && technicianUserIds.Contains(i.CreatedBy))
            .GroupBy(i => i.CreatedBy)
            .Select(g => new
            {
                UserId = g.Key,
                Count = g.Count(),
                Total = g.Sum(x => x.GrandTotal),
            })
            .ToListAsync(ct);

        var userNames = await db.Users.AsNoTracking()
            .Where(u => salesByUser.Select(s => s.UserId).Contains(u.Id))
            .Select(u => new { u.Id, Name = u.FullNameAr ?? u.FullName })
            .ToDictionaryAsync(u => u.Id, u => u.Name, ct);

        var rows = salesByUser
            .Select(s => new TechnicianPerformanceRowDto(
                s.UserId,
                userNames.GetValueOrDefault(s.UserId, $"#{s.UserId}"),
                s.Count,
                s.Total,
                s.Count > 0 ? s.Total / s.Count : 0,
                0))
            .OrderByDescending(r => r.SalesTotal)
            .Select((r, i) => r with { Rank = i + 1 })
            .ToList();

        if (rows.Count == 0)
        {
            var cashierSales = await db.SalesInvoices.AsNoTracking()
                .Where(i => branchIds.Contains(i.BranchId) && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo && PostedSales.Contains(i.Status))
                .GroupBy(i => i.CreatedBy)
                .Select(g => new { UserId = g.Key, Count = g.Count(), Total = g.Sum(x => x.GrandTotal) })
                .OrderByDescending(x => x.Total)
                .Take(10)
                .ToListAsync(ct);

            var allNames = await db.Users.AsNoTracking()
                .Where(u => cashierSales.Select(s => s.UserId).Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullNameAr ?? u.FullName, ct);

            rows = cashierSales.Select((s, i) => new TechnicianPerformanceRowDto(
                s.UserId,
                allNames.GetValueOrDefault(s.UserId, $"#{s.UserId}"),
                s.Count,
                s.Total,
                s.Count > 0 ? s.Total / s.Count : 0,
                i + 1)).ToList();
        }

        return new TechnicianPerformanceDto(dateFrom, dateTo, rows);
    }

    public async Task<BranchAnalyticsDto> GetBranchAnalyticsAsync(DateOnly dateFrom, DateOnly dateTo, CancellationToken ct)
    {
        var branches = await db.Branches.AsNoTracking().Where(b => b.IsActive).ToListAsync(ct);
        var rows = new List<BranchComparisonRowDto>();

        foreach (var b in branches)
        {
            var sales = await db.SalesInvoices.AsNoTracking()
                .Where(i => i.BranchId == b.Id && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo && PostedSales.Contains(i.Status))
                .SumAsync(i => i.GrandTotal, ct);

            var purchases = await db.PurchaseInvoices.AsNoTracking()
                .Where(i => i.BranchId == b.Id && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo && PostedPurchases.Contains(i.Status))
                .SumAsync(i => i.GrandTotal, ct);

            var invValue = await (
                from s in db.InventoryStocks.AsNoTracking()
                join p in db.Products.AsNoTracking() on s.ProductId equals p.Id
                where s.BranchId == b.Id && !p.IsDeleted && p.IsStockTracked
                select s.QuantityOnHand * s.WeightedAvgCost
            ).SumAsync(ct);

            var invoiceCount = await db.SalesInvoices.AsNoTracking()
                .CountAsync(i => i.BranchId == b.Id && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo && PostedSales.Contains(i.Status), ct);

            rows.Add(new BranchComparisonRowDto(b.Id, b.NameAr ?? b.Name, sales, purchases, invValue, invoiceCount));
        }

        return new BranchAnalyticsDto(dateFrom, dateTo, rows.OrderByDescending(r => r.Sales).ToList());
    }

    private sealed record ProductLineRow(
        decimal Quantity,
        decimal DiscountAmount,
        decimal TaxAmount,
        decimal LineTotal,
        decimal CostAmount,
        long InvoiceId,
        DateOnly InvoiceDate,
        InvoiceType InvoiceType,
        decimal GrandTotal,
        decimal PaidAmount);

    private static decimal SumChannel(List<ProductLineRow> lines, InvoiceType type, out decimal quantity)
    {
        var subset = lines.Where(x => x.InvoiceType == type).ToList();
        quantity = subset.Sum(x => x.Quantity);
        return subset.Sum(x => x.LineTotal);
    }

    private static int CountChannel(List<ProductLineRow> lines, InvoiceType type) =>
        lines.Count(x => x.InvoiceType == type);

    private async Task<IReadOnlyList<PaymentGroupBreakdownDto>> BuildProductPaymentGroupsAsync(
        List<ProductLineRow> lines,
        IReadOnlyList<long> branchIds,
        DateOnly dateFrom,
        DateOnly dateTo,
        CancellationToken ct)
    {
        if (lines.Count == 0)
            return [];

        var productTotalByInvoice = lines
            .GroupBy(x => x.InvoiceId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.LineTotal));

        var invoiceMeta = lines
            .GroupBy(x => x.InvoiceId)
            .ToDictionary(
                g => g.Key,
                g => new { g.First().GrandTotal, g.First().PaidAmount, g.First().InvoiceDate });

        var invoiceIds = productTotalByInvoice.Keys.ToList();

        var immediatePayments = await (
            from p in db.Payments.AsNoTracking()
            join a in db.Set<PaymentAllocation>().AsNoTracking() on p.Id equals a.PaymentId
            join i in db.SalesInvoices.AsNoTracking() on a.DocumentId equals i.Id
            join m in db.PaymentMethods.AsNoTracking() on p.PaymentMethodId equals m.Id
            where p.PaymentType == PaymentType.CustomerReceipt
                  && a.DocumentType == "sales_invoice"
                  && invoiceIds.Contains(i.Id)
                  && branchIds.Contains(i.BranchId)
                  && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                  && PostedSales.Contains(i.Status)
                  && p.PaymentDate == i.InvoiceDate
            select new
            {
                i.Id,
                i.GrandTotal,
                a.AllocatedAmount,
                m.Code,
            }
        ).ToListAsync(ct);

        var groupAmounts = new Dictionary<PaymentSettlementKind, (decimal Amount, int Count)>();

        foreach (var pay in immediatePayments)
        {
            if (!productTotalByInvoice.TryGetValue(pay.Id, out var productTotal))
                continue;
            if (pay.GrandTotal <= 0)
                continue;

            var share = productTotal / pay.GrandTotal;
            var allocated = pay.AllocatedAmount * share;
            var kind = PaymentMethodSettlement.Resolve(pay.Code);
            if (groupAmounts.TryGetValue(kind, out var existing))
                groupAmounts[kind] = (existing.Amount + allocated, existing.Count + 1);
            else
                groupAmounts[kind] = (allocated, 1);
        }

        foreach (var (invoiceId, productTotal) in productTotalByInvoice)
        {
            if (!invoiceMeta.TryGetValue(invoiceId, out var meta) || meta.GrandTotal <= 0)
                continue;

            var unpaid = meta.GrandTotal - meta.PaidAmount;
            if (unpaid <= 0.01m)
                continue;

            var share = productTotal / meta.GrandTotal;
            var credit = unpaid * share;
            var kind = PaymentSettlementKind.OnAccount;
            if (groupAmounts.TryGetValue(kind, out var existing))
                groupAmounts[kind] = (existing.Amount + credit, existing.Count);
            else
                groupAmounts[kind] = (credit, 0);
        }

        return groupAmounts
            .OrderBy(x => x.Key)
            .Select(g => new PaymentGroupBreakdownDto(
                (byte)g.Key,
                g.Key.ToString(),
                PaymentGroupNameAr(g.Key),
                g.Value.Amount,
                g.Value.Count))
            .ToList();
    }

    public byte[] BuildSalesCsv(SalesAnalyticsDto data)
    {
        var sb = new StringBuilder();
        sb.AppendLine("\uFEFFتقرير المبيعات");
        sb.AppendLine($"الفترة,{data.From:yyyy-MM-dd},{data.To:yyyy-MM-dd}");
        sb.AppendLine($"صافي المبيعات,{data.TotalNet}");
        sb.AppendLine($"المرتجعات,{data.TotalReturns}");
        sb.AppendLine($"عدد الفواتير,{data.TotalInvoices}");
        sb.AppendLine();
        sb.AppendLine("التاريخ,صافي المبيعات,مرتجعات,عدد الفواتير,نقطة البيع");
        foreach (var r in data.Trend)
            sb.AppendLine($"{r.Date:yyyy-MM-dd},{r.NetSales},{r.Returns},{r.InvoiceCount},{r.PosCount}");
        if (data.SalesByCategory is { Count: > 0 } categories)
        {
            sb.AppendLine();
            sb.AppendLine("الفئة,الإيراد,الكمية,عدد الأسطر");
            foreach (var c in data.SalesByCategory)
                sb.AppendLine($"\"{c.CategoryName}\",{c.Revenue},{c.Quantity},{c.LineCount}");
        }
        if (data.PaymentGroups is { Count: > 0 } groups)
        {
            sb.AppendLine();
            sb.AppendLine("مجموعة الدفع,المبلغ,عدد العمليات");
            foreach (var g in data.PaymentGroups)
                sb.AppendLine($"\"{g.NameAr}\",{g.Amount},{g.Count}");
        }
        sb.AppendLine();
        sb.AppendLine("أفضل المنتجات,الكمية,الإيراد");
        foreach (var p in data.TopProducts)
            sb.AppendLine($"\"{p.Name}\",{p.Quantity},{p.Revenue}");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}
