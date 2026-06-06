using ASMP.Application.Common;
using ASMP.Application.Modules.Reports.Dtos;
using ASMP.Domain.Inventory;
using ASMP.Domain.Purchases;
using ASMP.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Persistence;

internal sealed partial class ReportsDataAccess
{
    private static string InvoiceTypeLabelAr(InvoiceType type) => type switch
    {
        InvoiceType.Pos => "نقطة البيع",
        InvoiceType.ServiceOrder => "أمر صيانة",
        InvoiceType.Standard => "قياسي",
        _ => "أخرى",
    };

    public async Task<ProductReportDto?> GetProductReportAsync(
        long productId,
        IReadOnlyList<long> branchIds,
        DateOnly dateFrom,
        DateOnly dateTo,
        ReportGroupBy groupBy,
        CancellationToken ct)
    {
        var productRow = await (
            from p in db.Products.AsNoTracking()
            join c in db.Categories.AsNoTracking() on p.CategoryId equals c.Id into cj
            from c in cj.DefaultIfEmpty()
            where p.Id == productId && !p.IsDeleted
            select new
            {
                p.Id,
                p.Sku,
                p.Name,
                p.NameAr,
                p.Barcode,
                p.CategoryId,
                p.UnitOfMeasure,
                p.MinStockLevel,
                p.IsActive,
                p.IsStockTracked,
                CategoryName = c != null ? (c.NameAr ?? c.Name) : (string?)null,
            }
        ).FirstOrDefaultAsync(ct);

        if (productRow is null)
            return null;

        var branchId = branchIds[0];
        var fromDt = dateFrom.ToDateTime(TimeOnly.MinValue);
        var toDt = dateTo.ToDateTime(TimeOnly.MaxValue);

        var salesLinesRaw = await (
            from l in db.SalesInvoiceLines.AsNoTracking()
            join i in db.SalesInvoices.AsNoTracking() on l.InvoiceId equals i.Id
            join cust in db.Customers.AsNoTracking() on i.CustomerId equals cust.Id into cj
            from cust in cj.DefaultIfEmpty()
            where l.ProductId == productId
                  && branchIds.Contains(i.BranchId)
                  && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                  && PostedSales.Contains(i.Status)
            select new
            {
                l.Quantity,
                l.DiscountAmount,
                l.TaxAmount,
                l.LineTotal,
                l.CostAmount,
                l.LineNumber,
                l.UnitPrice,
                i.Id,
                i.InvoiceNumber,
                i.InvoiceDate,
                i.InvoiceType,
                i.GrandTotal,
                i.PaidAmount,
                i.CustomerId,
                CustDisplayName = cust != null ? cust.DisplayName : null,
                CustDisplayNameAr = cust != null ? cust.DisplayNameAr : null,
            }
        ).ToListAsync(ct);

        var salesLines = salesLinesRaw.Select(x => new
        {
            x.Quantity,
            x.DiscountAmount,
            x.TaxAmount,
            x.LineTotal,
            x.CostAmount,
            x.LineNumber,
            x.UnitPrice,
            x.Id,
            x.InvoiceNumber,
            x.InvoiceDate,
            x.InvoiceType,
            x.GrandTotal,
            x.PaidAmount,
            x.CustomerId,
            CustomerName = x.CustDisplayName != null || x.CustDisplayNameAr != null
                ? CustomerDisplayName.Choose(x.CustDisplayName, x.CustDisplayNameAr)
                : (string?)null,
        }).ToList();

        var returnLines = await (
            from rl in db.Set<SalesReturnLine>().AsNoTracking()
            join r in db.Set<SalesReturn>().AsNoTracking() on rl.ReturnId equals r.Id
            where rl.ProductId == productId
                  && branchIds.Contains(r.BranchId)
                  && r.ReturnDate >= dateFrom && r.ReturnDate <= dateTo
                  && r.Status == ReturnStatus.Posted
            select new { rl.Quantity, rl.LineTotal, r.ReturnDate }
        ).ToListAsync(ct);

        var grossRevenue = salesLines.Sum(x => x.LineTotal);
        var cogs = salesLines.Sum(x => x.CostAmount ?? 0m);
        var returnsAmount = returnLines.Sum(x => x.LineTotal);
        var returnsQty = returnLines.Sum(x => x.Quantity);

        var summary = new ProductSalesSummaryDto(
            salesLines.Sum(x => x.Quantity),
            grossRevenue,
            salesLines.Sum(x => x.DiscountAmount),
            salesLines.Sum(x => x.TaxAmount),
            grossRevenue,
            cogs,
            grossRevenue - returnsAmount - cogs,
            returnsAmount,
            returnsQty,
            salesLines.Count,
            salesLines.Select(x => x.Id).Distinct().Count());

        var returnsByDate = returnLines
            .GroupBy(x => x.ReturnDate)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.LineTotal));

        var trendRaw = salesLines
            .GroupBy(x => x.InvoiceDate)
            .Select(g =>
            {
                returnsByDate.TryGetValue(g.Key, out var ret);
                return new ProductTrendPointDto(
                    g.Key,
                    g.Sum(x => x.LineTotal),
                    g.Sum(x => x.Quantity),
                    ret,
                    g.Select(x => x.Id).Distinct().Count(),
                    g.Count(x => x.InvoiceType == InvoiceType.Pos));
            })
            .OrderBy(x => x.Date)
            .ToList();

        foreach (var retDate in returnsByDate.Keys.Except(trendRaw.Select(t => t.Date)))
        {
            trendRaw.Add(new ProductTrendPointDto(retDate, 0, 0, returnsByDate[retDate], 0, 0));
        }

        var trend = ReportTrendAggregator.GroupProductTrend(
            trendRaw.OrderBy(x => x.Date).ToList(),
            groupBy);

        var productLineRows = salesLines.Select(x => new ProductLineRow(
            x.Quantity,
            x.DiscountAmount,
            x.TaxAmount,
            x.LineTotal,
            x.CostAmount ?? 0m,
            x.Id,
            x.InvoiceDate,
            x.InvoiceType,
            x.GrandTotal,
            x.PaidAmount)).ToList();

        var channels = new ProductChannelBreakdownDto(
            SumChannel(productLineRows, InvoiceType.Pos, out var posLines),
            posLines,
            CountChannel(productLineRows, InvoiceType.Pos),
            SumChannel(productLineRows, InvoiceType.ServiceOrder, out var svcLines),
            svcLines,
            CountChannel(productLineRows, InvoiceType.ServiceOrder),
            SumChannel(productLineRows, InvoiceType.Standard, out var stdLines),
            stdLines,
            CountChannel(productLineRows, InvoiceType.Standard));

        var paymentGroups = await BuildProductPaymentGroupsAsync(productLineRows, branchIds, dateFrom, dateTo, ct);

        var purchaseLines = await (
            from l in db.PurchaseInvoiceLines.AsNoTracking()
            join i in db.PurchaseInvoices.AsNoTracking() on l.InvoiceId equals i.Id
            join s in db.Suppliers.AsNoTracking() on i.SupplierId equals s.Id
            where l.ProductId == productId
                  && branchIds.Contains(i.BranchId)
                  && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                  && PostedPurchases.Contains(i.Status)
            select new
            {
                l.Quantity,
                l.TaxAmount,
                l.LineTotal,
                l.UnitCost,
                l.LineNumber,
                i.Id,
                i.InvoiceNumber,
                i.InvoiceDate,
                i.SupplierId,
                SupplierName = s.NameAr ?? s.Name,
            }
        ).ToListAsync(ct);

        var purchaseReturnLines = await (
            from rl in db.PurchaseReturnLines.AsNoTracking()
            join r in db.PurchaseReturns.AsNoTracking() on rl.ReturnId equals r.Id
            where rl.ProductId == productId
                  && branchIds.Contains(r.BranchId)
                  && r.ReturnDate >= dateFrom && r.ReturnDate <= dateTo
            select new { rl.Quantity, rl.LineTotal, r.ReturnDate }
        ).ToListAsync(ct);

        var purchaseSummary = new ProductPurchaseSummaryDto(
            purchaseLines.Sum(x => x.Quantity),
            purchaseLines.Sum(x => x.LineTotal),
            purchaseLines.Sum(x => x.TaxAmount),
            purchaseLines.Sum(x => x.LineTotal),
            purchaseReturnLines.Sum(x => x.LineTotal),
            purchaseReturnLines.Sum(x => x.Quantity),
            purchaseLines.Count,
            purchaseLines.Select(x => x.Id).Distinct().Count());

        var purchaseReturnsByDate = purchaseReturnLines
            .GroupBy(x => x.ReturnDate)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.LineTotal));

        var purchaseTrendRaw = purchaseLines
            .GroupBy(x => x.InvoiceDate)
            .Select(g =>
            {
                purchaseReturnsByDate.TryGetValue(g.Key, out var ret);
                return new PurchaseTrendPointDto(
                    g.Key,
                    g.Sum(x => x.LineTotal),
                    ret,
                    g.Select(x => x.Id).Distinct().Count());
            })
            .OrderBy(x => x.Date)
            .ToList();

        foreach (var retDate in purchaseReturnsByDate.Keys.Except(purchaseTrendRaw.Select(t => t.Date)))
        {
            purchaseTrendRaw.Add(new PurchaseTrendPointDto(retDate, 0, purchaseReturnsByDate[retDate], 0));
        }

        var purchaseTrend = ReportTrendAggregator.GroupPurchaseTrend(
            purchaseTrendRaw.OrderBy(x => x.Date).ToList(),
            groupBy);

        var stockRow = await db.InventoryStocks.AsNoTracking()
            .Where(s => s.BranchId == branchId && s.ProductId == productId)
            .Select(s => new { s.QuantityOnHand, s.WeightedAvgCost })
            .FirstOrDefaultAsync(ct);

        var onHand = stockRow?.QuantityOnHand ?? 0m;
        var wac = stockRow?.WeightedAvgCost ?? 0m;
        var stockValue = onHand * wac;
        var shortage = productRow.MinStockLevel > 0 && onHand < productRow.MinStockLevel
            ? productRow.MinStockLevel - onHand
            : 0m;

        var stock = new ProductStockSnapshotDto(
            onHand,
            wac,
            stockValue,
            productRow.MinStockLevel,
            shortage,
            InventoryTransactionLabels.StockStatusLabel(onHand, productRow.MinStockLevel));

        var ledgerRows = await db.InventoryLedger.AsNoTracking()
            .Where(e => e.BranchId == branchId && e.ProductId == productId
                        && e.OccurredAt >= fromDt && e.OccurredAt <= toDt)
            .OrderBy(e => e.OccurredAt).ThenBy(e => e.Id)
            .ToListAsync(ct);

        var movementSummary = ledgerRows
            .GroupBy(e => e.TransactionType)
            .Select(g => new ProductMovementSummaryDto(
                (byte)g.Key,
                InventoryTransactionLabels.MovementLabel(g.Key),
                g.Count(),
                g.Sum(x => x.QuantityDelta)))
            .OrderByDescending(x => Math.Abs(x.QuantityDelta))
            .ToList();

        var movementDetails = ledgerRows.Select(e => new ProductMovementDetailDto(
            e.Id,
            DateOnly.FromDateTime(e.OccurredAt),
            e.OccurredAt.ToString("HH:mm"),
            (byte)e.TransactionType,
            InventoryTransactionLabels.MovementLabel(e.TransactionType),
            InventoryTransactionLabels.ReferenceLabel(e.ReferenceType, e.ReferenceId),
            e.QuantityDelta > 0 ? e.QuantityDelta : 0m,
            e.QuantityDelta < 0 ? Math.Abs(e.QuantityDelta) : 0m,
            e.QuantityAfter,
            e.UnitCost,
            e.TotalCost,
            e.Notes)).ToList();

        var salesLineDetails = salesLines
            .OrderBy(x => x.InvoiceDate).ThenBy(x => x.InvoiceNumber).ThenBy(x => x.LineNumber)
            .Select(x => new ProductSalesLineDetailDto(
                x.InvoiceDate,
                x.InvoiceNumber,
                x.CustomerName,
                InvoiceTypeLabelAr(x.InvoiceType),
                x.LineNumber,
                x.Quantity,
                x.UnitPrice,
                x.DiscountAmount,
                x.LineTotal))
            .ToList();

        var purchaseLineDetails = purchaseLines
            .OrderBy(x => x.InvoiceDate).ThenBy(x => x.InvoiceNumber).ThenBy(x => x.LineNumber)
            .Select(x => new ProductPurchaseLineDetailDto(
                x.InvoiceDate,
                x.InvoiceNumber,
                x.SupplierName,
                x.LineNumber,
                x.Quantity,
                x.UnitCost,
                x.TaxAmount,
                x.LineTotal))
            .ToList();

        var topCustomers = salesLines
            .GroupBy(x => new { x.CustomerId, x.CustomerName })
            .Select(g => new ProductTopCustomerDto(
                g.Key.CustomerId,
                g.Key.CustomerName ?? "عميل نقدي",
                g.Sum(x => x.LineTotal),
                g.Sum(x => x.Quantity),
                g.Select(x => x.Id).Distinct().Count()))
            .OrderByDescending(x => x.Revenue)
            .Take(10)
            .ToList();

        var topSuppliers = purchaseLines
            .GroupBy(x => new { x.SupplierId, x.SupplierName })
            .Select(g => new ProductTopSupplierDto(
                g.Key.SupplierId,
                g.Key.SupplierName,
                g.Sum(x => x.LineTotal),
                g.Sum(x => x.Quantity),
                g.Select(x => x.Id).Distinct().Count()))
            .OrderByDescending(x => x.Spend)
            .Take(5)
            .ToList();

        return new ProductReportDto(
            productRow.Id,
            productRow.Sku,
            productRow.Name,
            productRow.NameAr,
            productRow.CategoryId,
            productRow.CategoryName,
            productRow.UnitOfMeasure,
            productRow.Barcode,
            productRow.MinStockLevel,
            productRow.IsActive,
            productRow.IsStockTracked,
            null,
            dateFrom,
            dateTo,
            branchId,
            summary,
            purchaseSummary,
            stock,
            trend,
            purchaseTrend,
            paymentGroups,
            channels,
            movementSummary,
            movementDetails,
            salesLineDetails,
            purchaseLineDetails,
            topCustomers,
            topSuppliers);
    }
}
