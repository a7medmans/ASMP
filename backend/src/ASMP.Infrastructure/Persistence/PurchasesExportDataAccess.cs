using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Common;
using ASMP.Application.Modules.Purchases.Dtos;
using ASMP.Domain.Products;
using ASMP.Domain.Purchases;
using ASMP.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Persistence;

internal sealed class PurchasesExportDataAccess(AsmpDbContext db) : IPurchasesExportDataAccess
{
    private static readonly PurchaseInvoiceStatus[] PostedPurchases =
    [
        PurchaseInvoiceStatus.Posted,
        PurchaseInvoiceStatus.PartiallyPaid,
        PurchaseInvoiceStatus.Paid,
    ];

    public async Task<PurchaseInvoicesExportBundleDto> LoadFromReportsFiltersAsync(
        IReadOnlyList<long> branchIds,
        string branchName,
        DateOnly dateFrom,
        DateOnly dateTo,
        long? supplierId,
        int? categoryId,
        bool onlyUncategorized,
        CancellationToken ct)
    {
        if (branchIds.Count == 0)
            return EmptyBundle(dateFrom, dateTo, branchName, 0);

        var categoryFilterActive = categoryId.HasValue || onlyUncategorized;

        var invoiceQuery = db.PurchaseInvoices.AsNoTracking()
            .Where(i => branchIds.Contains(i.BranchId)
                        && i.InvoiceDate >= dateFrom
                        && i.InvoiceDate <= dateTo
                        && PostedPurchases.Contains(i.Status));

        if (supplierId.HasValue)
            invoiceQuery = invoiceQuery.Where(i => i.SupplierId == supplierId);

        if (categoryFilterActive)
        {
            if (onlyUncategorized)
            {
                invoiceQuery = invoiceQuery.Where(i => i.Lines.Any(l =>
                    !db.Products.Any(p => p.Id == l.ProductId && p.CategoryId.HasValue)));
            }
            else
            {
                invoiceQuery = invoiceQuery.Where(i => i.Lines.Any(l =>
                    db.Products.Any(p => p.Id == l.ProductId && p.CategoryId == categoryId)));
            }
        }

        var totalMatched = await invoiceQuery.LongCountAsync(ct);

        var invoices = await invoiceQuery
            .Include(i => i.Supplier)
            .Include(i => i.Lines)
            .OrderByDescending(i => i.InvoiceDate)
            .ThenByDescending(i => i.Id)
            .Take(5000)
            .ToListAsync(ct);

        if (invoices.Count == 0)
            return EmptyBundle(dateFrom, dateTo, branchName, totalMatched);

        return await BuildBundleAsync(
            totalMatched,
            branchName,
            dateFrom,
            dateTo,
            invoices,
            supplierId,
            categoryId,
            onlyUncategorized,
            ct);
    }

    private async Task<PurchaseInvoicesExportBundleDto> BuildBundleAsync(
        long totalMatched,
        string branchName,
        DateOnly dateFrom,
        DateOnly dateTo,
        IReadOnlyList<PurchaseInvoice> invoices,
        long? supplierId,
        int? categoryId,
        bool onlyUncategorized,
        CancellationToken ct)
    {
        var categoryFilterActive = categoryId.HasValue || onlyUncategorized;
        var today = AppDates.Today;

        var productIds = invoices.SelectMany(i => i.Lines).Select(l => l.ProductId).Distinct().ToList();
        var products = productIds.Count == 0
            ? new Dictionary<long, Product>()
            : await db.Products.AsNoTracking()
                .Include(p => p.Category)
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, ct);

        var ids = invoices.Select(i => i.Id).ToList();

        var returnedByInvoice = await db.PurchaseReturns.AsNoTracking()
            .Where(r => ids.Contains(r.OriginalInvoiceId))
            .GroupBy(r => r.OriginalInvoiceId)
            .Select(g => new { InvoiceId = g.Key, Total = g.Sum(x => x.GrandTotal) })
            .ToDictionaryAsync(x => x.InvoiceId, x => x.Total, ct);

        var paymentsRaw = await db.Set<Payment>().AsNoTracking()
            .Include(p => p.PaymentMethod)
            .Include(p => p.Allocations)
            .Where(p => p.PaymentType == PaymentType.SupplierPayment
                        && p.Allocations.Any(a => a.DocumentType == "purchase_invoice" && ids.Contains(a.DocumentId)))
            .ToListAsync(ct);

        var paymentRows = new List<PurchaseInvoiceExportPaymentDto>();
        foreach (var p in paymentsRaw)
        {
            foreach (var alloc in p.Allocations.Where(a =>
                         a.DocumentType == "purchase_invoice" && ids.Contains(a.DocumentId)))
            {
                var inv = invoices.FirstOrDefault(i => i.Id == alloc.DocumentId);
                if (inv == null) continue;

                var supplierName = ProductDisplayName.Choose(inv.Supplier.Name, inv.Supplier.NameAr);
                paymentRows.Add(new PurchaseInvoiceExportPaymentDto(
                    p.PaymentNumber,
                    p.PaymentDate,
                    inv.InvoiceNumber,
                    supplierName,
                    p.PaymentMethod.NameAr ?? p.PaymentMethod.Name,
                    alloc.AllocatedAmount,
                    p.ReferenceNumber));
            }
        }

        var paymentSummaryByInvoice = paymentRows
            .GroupBy(p => p.InvoiceNumber)
            .ToDictionary(
                g => g.Key,
                g => string.Join("، ", g
                    .GroupBy(x => x.MethodName)
                    .Select(m => $"{m.Key} ({m.Sum(x => x.Amount):N2})")));

        var returnsRaw = await db.PurchaseReturns.AsNoTracking()
            .Include(r => r.OriginalInvoice)
            .ThenInclude(i => i.Supplier)
            .Where(r => ids.Contains(r.OriginalInvoiceId))
            .OrderByDescending(r => r.ReturnDate)
            .Select(r => new
            {
                r.ReturnNumber,
                r.ReturnDate,
                r.OriginalInvoiceId,
                r.Subtotal,
                r.TaxAmount,
                r.GrandTotal,
                r.Reason,
                r.JournalEntryId,
                InvoiceNumber = r.OriginalInvoice.InvoiceNumber,
                SupplierName = r.OriginalInvoice.Supplier.Name,
                SupplierNameAr = r.OriginalInvoice.Supplier.NameAr,
            })
            .ToListAsync(ct);

        var exportHeaders = new List<PurchaseInvoiceExportHeaderDto>();
        var exportLines = new List<PurchaseInvoiceExportLineDto>();
        var exportReturns = new List<PurchaseInvoiceExportReturnDto>();

        foreach (var inv in invoices.OrderByDescending(i => i.InvoiceDate).ThenByDescending(i => i.Id))
        {
            returnedByInvoice.TryGetValue(inv.Id, out var returnsTotal);
            var netAfterReturns = inv.GrandTotal - returnsTotal;
            var balanceDue = inv.GrandTotal - inv.PaidAmount - returnsTotal;
            if (balanceDue < 0) balanceDue = 0;

            paymentSummaryByInvoice.TryGetValue(inv.InvoiceNumber, out var paySummary);

            int? daysOverdue = null;
            if (inv.DueDate.HasValue && inv.DueDate.Value < today && balanceDue > 0.01m)
                daysOverdue = today.DayNumber - inv.DueDate.Value.DayNumber;

            var supplierName = ProductDisplayName.Choose(inv.Supplier.Name, inv.Supplier.NameAr);

            var includedLines = inv.Lines
                .Where(l => !categoryFilterActive || LineMatchesCategory(l, categoryId, onlyUncategorized, products))
                .OrderBy(l => l.LineNumber)
                .ToList();

            if (categoryFilterActive && includedLines.Count == 0)
                continue;

            var lineSubtotalSum = includedLines.Sum(l => l.Quantity * l.UnitCost);
            var lineTaxSum = includedLines.Sum(l => l.TaxAmount);
            var lineTotalSum = includedLines.Sum(l => l.LineTotal);

            exportHeaders.Add(new PurchaseInvoiceExportHeaderDto(
                inv.InvoiceNumber,
                inv.SupplierInvoiceNumber,
                inv.InvoiceDate,
                inv.DueDate,
                inv.PostedAt,
                inv.CreatedAt,
                (byte)inv.Status,
                inv.SupplierId,
                inv.Supplier.Code,
                supplierName,
                inv.Supplier.Phone,
                inv.Supplier.TaxNumber,
                inv.Supplier.ContactPerson,
                inv.Supplier.PaymentTermsDays,
                lineSubtotalSum,
                lineTaxSum,
                lineTotalSum,
                inv.PaidAmount,
                returnsTotal,
                netAfterReturns,
                balanceDue,
                daysOverdue,
                PaymentStatusLabel((byte)inv.Status, balanceDue),
                null,
                null,
                inv.JournalEntryId,
                inv.AttachmentUrl,
                paySummary,
                inv.Notes));

            foreach (var line in includedLines)
            {
                products.TryGetValue(line.ProductId, out var product);
                var categoryName = product?.Category != null
                    ? ProductDisplayName.Choose(product.Category.Name, product.Category.NameAr)
                    : null;
                var itemName = ProductDisplayName.Choose(product?.Name, product?.NameAr);

                exportLines.Add(new PurchaseInvoiceExportLineDto(
                    inv.InvoiceNumber,
                    inv.InvoiceDate,
                    supplierName,
                    inv.Supplier.Code,
                    line.LineNumber,
                    product?.Sku,
                    product?.Barcode,
                    itemName,
                    product?.NameAr,
                    product?.UnitOfMeasure ?? "PCS",
                    line.Quantity,
                    line.UnitCost,
                    line.Quantity * line.UnitCost,
                    line.TaxRate,
                    line.TaxAmount,
                    line.LineTotal,
                    categoryName));
            }
        }

        foreach (var ret in returnsRaw)
        {
            var supplierName = ProductDisplayName.Choose(ret.SupplierName, ret.SupplierNameAr);
            exportReturns.Add(new PurchaseInvoiceExportReturnDto(
                ret.ReturnNumber,
                ret.ReturnDate,
                ret.InvoiceNumber,
                supplierName,
                ret.Subtotal,
                ret.TaxAmount,
                ret.GrandTotal,
                ret.Reason,
                ret.JournalEntryId));
        }

        return new PurchaseInvoicesExportBundleDto(
            dateFrom,
            dateTo,
            branchName,
            exportHeaders.Count,
            totalMatched,
            DateTime.UtcNow,
            exportHeaders,
            exportLines,
            paymentRows,
            exportReturns,
            [],
            [],
            [],
            []);
    }

    private static bool LineMatchesCategory(
        PurchaseInvoiceLine line,
        int? categoryId,
        bool onlyUncategorized,
        IReadOnlyDictionary<long, Product> products)
    {
        if (!onlyUncategorized && !categoryId.HasValue)
            return true;

        if (!products.TryGetValue(line.ProductId, out var product))
            return onlyUncategorized;

        if (onlyUncategorized)
            return !product.CategoryId.HasValue;

        return product.CategoryId == categoryId;
    }

    private static string PaymentStatusLabel(byte status, decimal balanceDue) => status switch
    {
        1 => "مسودة",
        5 => "ملغاة",
        6 => "مرتجعة",
        4 => "مدفوعة",
        3 => "مدفوعة جزئياً",
        _ => balanceDue <= 0.01m ? "مسددة" : "غير مسددة",
    };

    private static PurchaseInvoicesExportBundleDto EmptyBundle(
        DateOnly dateFrom,
        DateOnly dateTo,
        string branchName,
        long totalMatched) =>
        new(dateFrom, dateTo, branchName, 0, totalMatched, DateTime.UtcNow,
            [], [], [], [], [], [], [], []);
}
