using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Common;
using ASMP.Application.Modules.Sales.Dtos;
using ASMP.Domain.Customers;
using ASMP.Domain.Products;
using ASMP.Domain.Sales;
using ASMP.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Persistence;

internal sealed class SalesExportDataAccess(AsmpDbContext db) : ISalesExportDataAccess
{
    private static readonly InvoiceStatus[] PostedSales =
    [
        InvoiceStatus.Posted, InvoiceStatus.PartiallyPaid, InvoiceStatus.Paid, InvoiceStatus.Returned,
    ];

    public async Task<SalesInvoicesExportBundleDto> LoadFromInvoiceListAsync(
        IReadOnlyList<SalesInvoiceListItemDto> headers,
        long totalMatched,
        string branchName,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        CancellationToken ct)
    {
        if (headers.Count == 0)
            return EmptyBundle(dateFrom, dateTo, branchName, totalMatched);

        var ids = headers.Select(h => h.Id).ToList();
        var invoices = await db.SalesInvoices.AsNoTracking()
            .Include(i => i.Lines)
            .Where(i => ids.Contains(i.Id))
            .ToListAsync(ct);

        return await BuildBundleAsync(
            headers.ToDictionary(h => h.Id),
            totalMatched,
            branchName,
            dateFrom,
            dateTo,
            invoices,
            categoryId: null,
            onlyUncategorized: false,
            ct);
    }

    public async Task<SalesInvoicesExportBundleDto> LoadFromReportsFiltersAsync(
        IReadOnlyList<long> branchIds,
        string branchName,
        DateOnly dateFrom,
        DateOnly dateTo,
        int? categoryId,
        bool onlyUncategorized,
        CancellationToken ct)
    {
        if (branchIds.Count == 0)
            return EmptyBundle(dateFrom, dateTo, branchName, 0);

        var categoryFilterActive = categoryId.HasValue || onlyUncategorized;

        var invoiceQuery = db.SalesInvoices.AsNoTracking()
            .Where(i => branchIds.Contains(i.BranchId)
                        && i.InvoiceDate >= dateFrom
                        && i.InvoiceDate <= dateTo
                        && PostedSales.Contains(i.Status));

        if (categoryFilterActive)
        {
            if (onlyUncategorized)
            {
                invoiceQuery = invoiceQuery.Where(i => i.Lines.Any(l =>
                    !l.ProductId.HasValue ||
                    !db.Products.Any(p => p.Id == l.ProductId && p.CategoryId.HasValue)));
            }
            else
            {
                invoiceQuery = invoiceQuery.Where(i => i.Lines.Any(l =>
                    l.ProductId.HasValue &&
                    db.Products.Any(p => p.Id == l.ProductId && p.CategoryId == categoryId)));
            }
        }

        var totalMatched = await invoiceQuery.LongCountAsync(ct);

        var invoices = await invoiceQuery
            .Include(i => i.Lines)
            .OrderByDescending(i => i.InvoiceDate)
            .ThenByDescending(i => i.Id)
            .Take(5000)
            .ToListAsync(ct);

        if (invoices.Count == 0)
            return EmptyBundle(dateFrom, dateTo, branchName, totalMatched);

        return await BuildBundleAsync(
            null,
            totalMatched,
            branchName,
            dateFrom,
            dateTo,
            invoices,
            categoryId,
            onlyUncategorized,
            ct);
    }

    private async Task<SalesInvoicesExportBundleDto> BuildBundleAsync(
        IReadOnlyDictionary<long, SalesInvoiceListItemDto>? headerById,
        long totalMatched,
        string branchName,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        IReadOnlyList<SalesInvoice> invoices,
        int? categoryId,
        bool onlyUncategorized,
        CancellationToken ct)
    {
        var categoryFilterActive = categoryId.HasValue || onlyUncategorized;

        var customerIds = invoices.Where(i => i.CustomerId.HasValue).Select(i => i.CustomerId!.Value).Distinct().ToList();
        var customers = customerIds.Count == 0
            ? new Dictionary<long, Customer>()
            : await db.Customers.AsNoTracking()
                .Where(c => customerIds.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, ct);

        var vehicleIds = invoices.Where(i => i.VehicleId.HasValue).Select(i => i.VehicleId!.Value).Distinct().ToList();
        var vehicles = vehicleIds.Count == 0
            ? new Dictionary<long, string>()
            : await db.Set<Vehicle>().AsNoTracking()
                .Where(v => vehicleIds.Contains(v.Id))
                .ToDictionaryAsync(v => v.Id, v => v.PlateNumber, ct);

        var productIds = invoices.SelectMany(i => i.Lines).Where(l => l.ProductId.HasValue)
            .Select(l => l.ProductId!.Value).Distinct().ToList();
        var products = productIds.Count == 0
            ? new Dictionary<long, Product>()
            : await db.Products.AsNoTracking()
                .Include(p => p.Category)
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, ct);

        var ids = invoices.Select(i => i.Id).ToList();

        var paymentNamesRaw = ids.Count == 0
            ? []
            : await db.Set<PaymentAllocation>().AsNoTracking()
                .Where(a => a.DocumentType == "sales_invoice" && ids.Contains(a.DocumentId))
                .Select(a => new { a.DocumentId, Name = a.Payment.PaymentMethod.NameAr ?? a.Payment.PaymentMethod.Name })
                .ToListAsync(ct);

        var paymentNamesByInvoice = paymentNamesRaw
            .GroupBy(x => x.DocumentId)
            .ToDictionary(g => g.Key, g => string.Join(" + ", g.Select(x => x.Name).Distinct()));

        var returns = await db.Set<SalesReturn>().AsNoTracking()
            .Where(r => ids.Contains(r.OriginalInvoiceId))
            .Select(r => new
            {
                r.ReturnNumber,
                r.ReturnDate,
                r.OriginalInvoiceId,
                r.GrandTotal,
                r.Reason,
                Status = (byte)r.Status,
            })
            .ToListAsync(ct);

        var returnsByInvoice = returns.GroupBy(r => r.OriginalInvoiceId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.GrandTotal));

        var paymentsRaw = await db.Set<Payment>().AsNoTracking()
            .Include(p => p.PaymentMethod)
            .Include(p => p.Allocations)
            .Where(p => p.Allocations.Any(a => a.DocumentType == "sales_invoice" && ids.Contains(a.DocumentId)))
            .ToListAsync(ct);

        var paymentRows = new List<SalesInvoiceExportPaymentDto>();
        foreach (var p in paymentsRaw)
        {
            var invoiceId = p.Allocations
                .Where(a => a.DocumentType == "sales_invoice" && ids.Contains(a.DocumentId))
                .Select(a => a.DocumentId)
                .FirstOrDefault();

            var inv = invoices.FirstOrDefault(i => i.Id == invoiceId);
            if (inv == null) continue;

            var listItem = headerById?.GetValueOrDefault(invoiceId);
            string? customerName = null;
            if (p.CustomerId.HasValue && customers.TryGetValue(p.CustomerId.Value, out var pc))
                customerName = CustomerDisplayName.Choose(pc.DisplayName, pc.DisplayNameAr);

            paymentRows.Add(new SalesInvoiceExportPaymentDto(
                p.PaymentNumber,
                p.PaymentDate,
                inv.InvoiceNumber,
                customerName ?? listItem?.CustomerName,
                p.PaymentMethod.NameAr ?? p.PaymentMethod.Name,
                p.Amount,
                p.ReferenceNumber));
        }

        var exportHeaders = new List<SalesInvoiceExportHeaderDto>();
        var exportLines = new List<SalesInvoiceExportLineDto>();

        foreach (var inv in invoices.OrderByDescending(i => i.InvoiceDate).ThenByDescending(i => i.Id))
        {
            var listItem = headerById?.GetValueOrDefault(inv.Id);
            customers.TryGetValue(inv.CustomerId ?? 0, out var customer);
            returnsByInvoice.TryGetValue(inv.Id, out var returnsTotal);
            vehicles.TryGetValue(inv.VehicleId ?? 0, out var plate);
            paymentNamesByInvoice.TryGetValue(inv.Id, out var paymentSummary);

            var customerDisplay = customer != null
                ? CustomerDisplayName.Choose(customer.DisplayName, customer.DisplayNameAr)
                : listItem?.CustomerName;
            var vehiclePlate = listItem?.VehiclePlate ?? plate;
            var paymentMethodsSummary = listItem?.PaymentMethodsSummary ?? paymentSummary;

            var includedLines = inv.Lines
                .Where(l => !categoryFilterActive || LineMatchesCategory(l, categoryId, onlyUncategorized, products))
                .OrderBy(l => l.LineNumber)
                .ToList();

            if (categoryFilterActive && includedLines.Count == 0)
                continue;

            var cogs = includedLines.Sum(l => l.CostAmount ?? 0);
            var lineSubtotalSum = includedLines.Sum(l => l.LineTotal - l.TaxAmount);
            var lineDiscountSum = includedLines.Sum(l => l.DiscountAmount);
            var lineTaxSum = includedLines.Sum(l => l.TaxAmount);
            var lineTotalSum = includedLines.Sum(l => l.LineTotal);
            var grossProfit = lineSubtotalSum - cogs;

            exportHeaders.Add(new SalesInvoiceExportHeaderDto(
                inv.InvoiceNumber,
                inv.InvoiceDate,
                inv.DueDate,
                inv.PostedAt,
                (byte)inv.InvoiceType,
                (byte)inv.Status,
                (byte)inv.PaymentStatus,
                inv.CustomerId,
                customerDisplay,
                customer?.Phone,
                customer?.TaxNumber,
                inv.VehicleId,
                vehiclePlate,
                inv.ServiceOrderId,
                lineSubtotalSum + lineDiscountSum,
                lineDiscountSum,
                lineTaxSum,
                lineTotalSum,
                inv.PaidAmount,
                inv.GrandTotal - inv.PaidAmount,
                cogs,
                grossProfit,
                returnsTotal,
                paymentMethodsSummary,
                inv.Notes));

            foreach (var line in includedLines)
            {
                Product? product = null;
                if (line.ProductId.HasValue)
                    products.TryGetValue(line.ProductId.Value, out product);

                var lineSubtotal = line.LineTotal - line.TaxAmount;
                var lineCost = line.CostAmount;
                var lineProfit = lineCost.HasValue ? lineSubtotal - lineCost.Value : (decimal?)null;
                var categoryName = product?.Category != null
                    ? ProductDisplayName.Choose(product.Category.Name, product.Category.NameAr)
                    : null;
                var itemName = product != null
                    ? ProductDisplayName.Choose(product.Name, product.NameAr)
                    : line.Description;

                exportLines.Add(new SalesInvoiceExportLineDto(
                    inv.InvoiceNumber,
                    inv.InvoiceDate,
                    line.LineNumber,
                    product?.Sku,
                    product?.Barcode,
                    itemName,
                    line.ProductId.HasValue ? "منتج" : "خدمة",
                    line.Quantity,
                    product?.UnitOfMeasure ?? "PCS",
                    line.UnitPrice,
                    line.DiscountAmount,
                    lineSubtotal,
                    line.TaxRate,
                    line.TaxAmount,
                    line.LineTotal,
                    lineCost,
                    lineProfit,
                    customerDisplay,
                    categoryName));
            }
        }

        var returnRows = returns.Select(r =>
        {
            var inv = invoices.FirstOrDefault(i => i.Id == r.OriginalInvoiceId);
            SalesInvoiceListItemDto? listItem = null;
            if (headerById != null && headerById.TryGetValue(r.OriginalInvoiceId, out var found))
                listItem = found;
            return new SalesInvoiceExportReturnDto(
                r.ReturnNumber,
                r.ReturnDate,
                inv?.InvoiceNumber ?? "",
                listItem?.CustomerName,
                r.GrandTotal,
                r.Reason,
                r.Status);
        }).ToList();

        return new SalesInvoicesExportBundleDto(
            dateFrom,
            dateTo,
            branchName,
            exportHeaders.Count,
            totalMatched,
            exportHeaders,
            exportLines,
            paymentRows,
            returnRows);
    }

    private static bool LineMatchesCategory(
        SalesInvoiceLine line,
        int? categoryId,
        bool onlyUncategorized,
        IReadOnlyDictionary<long, Product> products)
    {
        if (!onlyUncategorized && !categoryId.HasValue)
            return true;

        if (!line.ProductId.HasValue)
            return onlyUncategorized;

        if (!products.TryGetValue(line.ProductId.Value, out var product))
            return onlyUncategorized;

        if (onlyUncategorized)
            return !product.CategoryId.HasValue;

        return product.CategoryId == categoryId;
    }

    private static SalesInvoicesExportBundleDto EmptyBundle(
        DateOnly? dateFrom,
        DateOnly? dateTo,
        string branchName,
        long totalMatched) =>
        new(dateFrom, dateTo, branchName, 0, totalMatched, [], [], [], []);
}
