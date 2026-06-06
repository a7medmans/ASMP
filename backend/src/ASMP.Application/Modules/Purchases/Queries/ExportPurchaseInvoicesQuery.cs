using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Purchases.Dtos;
using ASMP.Domain.Common;
using ASMP.Domain.Products;
using ASMP.Domain.Purchases;
using ASMP.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Purchases.Queries;

public sealed record ExportPurchaseInvoicesQuery(
    PagedRequest Request,
    long? BranchId,
    long? SupplierId,
    DateOnly? DateFrom,
    DateOnly? DateTo,
    byte? Status,
    bool OutstandingOnly,
    bool OverdueOnly,
    bool DueTodayOnly,
    bool DueSoonOnly,
    string? AgingBucket,
    string Format) : IQuery<Result<PurchaseExportFileDto>>;

internal sealed class ExportPurchaseInvoicesQueryHandler(
    IDispatcher dispatcher,
    IUnitOfWork uow,
    IPosDataAccess posData,
    IPurchasesExportBuilder exportBuilder,
    ICurrentUser user)
    : IQueryHandler<ExportPurchaseInvoicesQuery, Result<PurchaseExportFileDto>>
{
    public async Task<Result<PurchaseExportFileDto>> HandleAsync(ExportPurchaseInvoicesQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var listReq = new PagedRequest { Page = 1, PageSize = 5000, Search = query.Request.Search };
        var list = await dispatcher.QueryAsync(
            new ListPurchaseInvoicesQuery(
                listReq, query.BranchId, query.SupplierId, query.DateFrom, query.DateTo, query.Status,
                query.OutstandingOnly, query.OverdueOnly, query.DueTodayOnly, query.DueSoonOnly,
                query.AgingBucket),
            ct);

        var branchName = await posData.GetBranchDisplayNameAsync(branch.Value, ct);
        var aging = await dispatcher.QueryAsync(new GetApAgingQuery(query.BranchId), ct);
        var agingRows = aging.Buckets
            .Select(b => new ApAgingExportRowDto(b.Label, b.InvoiceCount, b.TotalBalance))
            .ToList();

        var bundle = await LoadBundleAsync(
            list.Items, list.TotalItems, branchName, query.DateFrom, query.DateTo, agingRows, ct);

        var stamp = DateTime.UtcNow.ToString("yyyyMMdd");
        if (query.Format == "pdf")
        {
            return new PurchaseExportFileDto(
                exportBuilder.BuildPdfHtml(bundle),
                "text/html; charset=utf-8",
                $"purchase-invoices-{stamp}.html");
        }

        return new PurchaseExportFileDto(
            exportBuilder.BuildExcel(bundle),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"purchase-invoices-{stamp}.xlsx");
    }

    private async Task<PurchaseInvoicesExportBundleDto> LoadBundleAsync(
        IReadOnlyList<PurchaseInvoiceListItemDto> headers,
        long totalMatched,
        string branchName,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        IReadOnlyList<ApAgingExportRowDto> agingRows,
        CancellationToken ct)
    {
        var exportedAt = DateTime.UtcNow;
        if (headers.Count == 0)
        {
            return new PurchaseInvoicesExportBundleDto(
                dateFrom, dateTo, branchName, 0, totalMatched, exportedAt,
                [], [], [], [], [], [], [], agingRows);
        }

        var ids = headers.Select(h => h.Id).ToList();
        var headerById = headers.ToDictionary(h => h.Id);
        var today = AppDates.Today;

        var returnedByInvoice = await uow.Repository<PurchaseReturn>().QueryNoTracking()
            .Where(r => ids.Contains(r.OriginalInvoiceId))
            .GroupBy(r => r.OriginalInvoiceId)
            .Select(g => new { InvoiceId = g.Key, Total = g.Sum(x => x.GrandTotal) })
            .ToDictionaryAsync(x => x.InvoiceId, x => x.Total, ct);

        var invoices = await uow.Repository<PurchaseInvoice>().QueryNoTracking()
            .Include(i => i.Supplier)
            .Include(i => i.Lines)
            .Where(i => ids.Contains(i.Id))
            .ToListAsync(ct);

        var orderIds = invoices.Where(i => i.PurchaseOrderId.HasValue).Select(i => i.PurchaseOrderId!.Value).Distinct().ToList();
        var orderNumbers = orderIds.Count == 0
            ? new Dictionary<long, string>()
            : await uow.Repository<PurchaseOrder>().QueryNoTracking()
                .Where(o => orderIds.Contains(o.Id))
                .ToDictionaryAsync(o => o.Id, o => o.OrderNumber, ct);

        var grnIds = invoices.Where(i => i.GoodsReceiptId.HasValue).Select(i => i.GoodsReceiptId!.Value).Distinct().ToList();
        var grnNumbers = grnIds.Count == 0
            ? new Dictionary<long, string>()
            : await uow.Repository<GoodsReceiptNote>().QueryNoTracking()
                .Where(g => grnIds.Contains(g.Id))
                .ToDictionaryAsync(g => g.Id, g => g.GrnNumber, ct);

        var productIds = invoices.SelectMany(i => i.Lines).Select(l => l.ProductId).Distinct().ToList();
        var products = productIds.Count == 0
            ? new Dictionary<long, Product>()
            : await uow.Repository<Product>().QueryNoTracking()
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, ct);

        var paymentsRaw = await uow.Repository<Payment>().QueryNoTracking()
            .Include(p => p.PaymentMethod)
            .Include(p => p.Allocations)
            .Where(p => p.Allocations.Any(a => a.DocumentType == "purchase_invoice" && ids.Contains(a.DocumentId)))
            .ToListAsync(ct);

        var paymentRows = new List<PurchaseInvoiceExportPaymentDto>();
        foreach (var p in paymentsRaw)
        {
            foreach (var alloc in p.Allocations.Where(a => a.DocumentType == "purchase_invoice" && ids.Contains(a.DocumentId)))
            {
                if (!headerById.TryGetValue(alloc.DocumentId, out var inv)) continue;
                paymentRows.Add(new PurchaseInvoiceExportPaymentDto(
                    p.PaymentNumber,
                    p.PaymentDate,
                    inv.InvoiceNumber,
                    inv.SupplierName,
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

        var returnsRaw = await uow.Repository<PurchaseReturn>().QueryNoTracking()
            .Include(r => r.Lines)
            .Include(r => r.OriginalInvoice)
            .ThenInclude(i => i.Supplier)
            .Where(r => ids.Contains(r.OriginalInvoiceId))
            .OrderByDescending(r => r.ReturnDate)
            .ToListAsync(ct);

        var returnProductIds = returnsRaw.SelectMany(r => r.Lines).Select(l => l.ProductId).Distinct().ToList();
        foreach (var pid in returnProductIds)
        {
            if (products.ContainsKey(pid)) continue;
            var p = await uow.Repository<Product>().QueryNoTracking().FirstOrDefaultAsync(x => x.Id == pid, ct);
            if (p is not null) products[pid] = p;
        }

        var exportHeaders = new List<PurchaseInvoiceExportHeaderDto>();
        var exportLines = new List<PurchaseInvoiceExportLineDto>();
        var exportReturns = new List<PurchaseInvoiceExportReturnDto>();
        var exportReturnLines = new List<PurchaseInvoiceExportReturnLineDto>();
        var openInvoices = new List<PurchaseOpenApInvoiceDto>();

        foreach (var inv in invoices.OrderByDescending(i => i.InvoiceDate).ThenByDescending(i => i.Id))
        {
            if (!headerById.TryGetValue(inv.Id, out var listItem)) continue;

            returnedByInvoice.TryGetValue(inv.Id, out var returnsTotal);
            var netAfterReturns = inv.GrandTotal - returnsTotal;
            var balanceDue = listItem.BalanceDue;

            string? orderNumber = null;
            if (inv.PurchaseOrderId.HasValue)
                orderNumbers.TryGetValue(inv.PurchaseOrderId.Value, out orderNumber);

            string? grnNumber = null;
            if (inv.GoodsReceiptId.HasValue)
                grnNumbers.TryGetValue(inv.GoodsReceiptId.Value, out grnNumber);

            paymentSummaryByInvoice.TryGetValue(inv.InvoiceNumber, out var paySummary);

            int? daysOverdue = null;
            if (inv.DueDate.HasValue && inv.DueDate.Value < today && balanceDue > 0.01m)
                daysOverdue = today.DayNumber - inv.DueDate.Value.DayNumber;

            var supplierName = SupplierDisplay.Name(inv.Supplier.Name, inv.Supplier.NameAr);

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
                inv.Subtotal,
                inv.TaxAmount,
                inv.GrandTotal,
                inv.PaidAmount,
                returnsTotal,
                netAfterReturns,
                balanceDue,
                daysOverdue,
                PaymentStatusLabel((byte)inv.Status, balanceDue),
                orderNumber,
                grnNumber,
                inv.JournalEntryId,
                inv.AttachmentUrl,
                paySummary,
                inv.Notes));

            if (balanceDue > 0.01m && inv.Status is not PurchaseInvoiceStatus.Draft and not PurchaseInvoiceStatus.Void)
            {
                openInvoices.Add(new PurchaseOpenApInvoiceDto(
                    inv.InvoiceNumber,
                    supplierName,
                    inv.Supplier.TaxNumber,
                    inv.InvoiceDate,
                    inv.DueDate,
                    daysOverdue,
                    inv.GrandTotal,
                    inv.PaidAmount,
                    returnsTotal,
                    balanceDue,
                    (byte)inv.Status));
            }

            foreach (var line in inv.Lines.OrderBy(l => l.LineNumber))
            {
                products.TryGetValue(line.ProductId, out var product);
                var lineSubtotal = line.Quantity * line.UnitCost;
                exportLines.Add(new PurchaseInvoiceExportLineDto(
                    inv.InvoiceNumber,
                    inv.InvoiceDate,
                    supplierName,
                    inv.Supplier.Code,
                    line.LineNumber,
                    product?.Sku,
                    product?.Barcode,
                    ProductDisplayName.Choose(product?.Name, product?.NameAr),
                    ProductDisplayName.Choose(product?.Name, product?.NameAr),
                    product?.UnitOfMeasure ?? "PCS",
                    line.Quantity,
                    line.UnitCost,
                    lineSubtotal,
                    line.TaxRate,
                    line.TaxAmount,
                    line.LineTotal));
            }
        }

        foreach (var ret in returnsRaw)
        {
            var supplierName = SupplierDisplay.Name(ret.OriginalInvoice.Supplier.Name, ret.OriginalInvoice.Supplier.NameAr);
            exportReturns.Add(new PurchaseInvoiceExportReturnDto(
                ret.ReturnNumber,
                ret.ReturnDate,
                ret.OriginalInvoice.InvoiceNumber,
                supplierName,
                ret.Subtotal,
                ret.TaxAmount,
                ret.GrandTotal,
                ret.Reason,
                ret.JournalEntryId));

            var lineNum = 1;
            foreach (var line in ret.Lines)
            {
                products.TryGetValue(line.ProductId, out var product);
                exportReturnLines.Add(new PurchaseInvoiceExportReturnLineDto(
                    ret.ReturnNumber,
                    ret.OriginalInvoice.InvoiceNumber,
                    ret.ReturnDate,
                    supplierName,
                    lineNum++,
                    product?.Sku,
                    ProductDisplayName.Choose(product?.Name, product?.NameAr),
                    line.Quantity,
                    line.UnitCost,
                    line.TaxAmount,
                    line.LineTotal));
            }
        }

        var supplierSummaries = exportHeaders
            .GroupBy(h => h.SupplierId)
            .Select(g =>
            {
                var first = g.First();
                return new PurchaseSupplierSummaryDto(
                    g.Key,
                    first.SupplierCode,
                    first.SupplierName,
                    first.SupplierTaxNumber,
                    g.Count(),
                    g.Sum(x => x.Subtotal),
                    g.Sum(x => x.TaxAmount),
                    g.Sum(x => x.GrandTotal),
                    g.Sum(x => x.PaidAmount),
                    g.Sum(x => x.ReturnsTotal),
                    g.Sum(x => x.BalanceDue));
            })
            .OrderByDescending(s => s.GrandTotal)
            .ToList();

        return new PurchaseInvoicesExportBundleDto(
            dateFrom,
            dateTo,
            branchName,
            exportHeaders.Count,
            totalMatched,
            exportedAt,
            exportHeaders,
            exportLines,
            paymentRows,
            exportReturns,
            exportReturnLines,
            supplierSummaries,
            openInvoices.OrderByDescending(o => o.DaysOverdue ?? 0).ToList(),
            agingRows);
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
}
