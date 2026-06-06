using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Purchases.Dtos;
using ASMP.Domain.Common;
using ASMP.Domain.Customers;
using ASMP.Domain.Inventory;
using ASMP.Domain.Products;
using ASMP.Domain.Purchases;
using ASMP.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Purchases.Queries;

public sealed record ListSuppliersQuery(PagedRequest Request, long? BranchId, bool? ActiveOnly)
    : IQuery<PagedResult<SupplierListItemDto>>;

internal sealed class ListSuppliersQueryHandler(IUnitOfWork uow, IPurchasesDataAccess data, ICurrentUser user)
    : IQueryHandler<ListSuppliersQuery, PagedResult<SupplierListItemDto>>
{
    public async Task<PagedResult<SupplierListItemDto>> HandleAsync(ListSuppliersQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        long? branchId = branch.IsSuccess ? branch.Value : null;

        var req = query.Request;
        var q = uow.Repository<Supplier>().QueryNoTracking();
        if (query.ActiveOnly == true) q = q.Where(s => s.IsActive);

        if (!string.IsNullOrWhiteSpace(req.Search))
            q = SupplierSearchFilter.Apply(q, req.Search);

        var total = await q.LongCountAsync(ct);
        var suppliers = await q.OrderBy(s => s.NameAr ?? s.Name).Skip(req.Skip).Take(req.SafePageSize)
            .Select(s => new { s.Id, s.PublicId, s.Code, s.Name, s.NameAr, s.Phone, s.IsActive })
            .ToListAsync(ct);

        var items = new List<SupplierListItemDto>();
        foreach (var s in suppliers)
        {
            var balance = branchId.HasValue
                ? await data.GetSupplierBalanceAsync(s.Id, branchId.Value, ct)
                : 0;
            items.Add(new SupplierListItemDto(s.Id, s.PublicId, s.Code, s.Name, s.NameAr, s.Phone, s.IsActive, balance));
        }

        return new PagedResult<SupplierListItemDto>(items, req.SafePage, req.SafePageSize, total);
    }
}

public sealed record LookupSuppliersQuery(string Query, int Limit = 10) : IQuery<IReadOnlyList<SupplierLookupItemDto>>;

internal sealed class LookupSuppliersQueryHandler(IUnitOfWork uow)
    : IQueryHandler<LookupSuppliersQuery, IReadOnlyList<SupplierLookupItemDto>>
{
    public async Task<IReadOnlyList<SupplierLookupItemDto>> HandleAsync(LookupSuppliersQuery query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query.Query)) return [];
        var limit = query.Limit is < 1 or > 50 ? 10 : query.Limit;
        return await SupplierSearchFilter.Apply(
                uow.Repository<Supplier>().QueryNoTracking().Where(x => x.IsActive),
                query.Query)
            .OrderBy(x => x.NameAr ?? x.Name).Take(limit)
            .Select(x => new SupplierLookupItemDto(x.Id, x.Code, x.Name, x.NameAr, x.Phone))
            .ToListAsync(ct);
    }
}

file static class SupplierSearchFilter
{
    public static IQueryable<Supplier> Apply(IQueryable<Supplier> q, string search)
    {
        var s = search.Trim();
        var searchDigits = Customer.ExtractDigits(s);
        var searchMobileKey = Customer.SaudiMobileKey(s);

        return q.Where(x =>
            EF.Functions.Like(x.Name, $"%{s}%") ||
            EF.Functions.Like(x.Code, $"%{s}%") ||
            (x.NameAr != null && EF.Functions.Like(x.NameAr, $"%{s}%")) ||
            (searchDigits.Length >= 2 && x.Phone != null && EF.Functions.Like(x.Phone, $"%{searchDigits}%")) ||
            (searchMobileKey != null && x.Phone != null && EF.Functions.Like(x.Phone, $"%{searchMobileKey}%")));
    }
}

public sealed record SuggestSupplierInvoiceNumberQuery(long? BranchId, long? ExcludeInvoiceId)
    : IQuery<Result<string>>;

internal sealed class SuggestSupplierInvoiceNumberQueryHandler(
    IPurchasesDataAccess purchases, ICurrentUser user)
    : IQueryHandler<SuggestSupplierInvoiceNumberQuery, Result<string>>
{
    public async Task<Result<string>> HandleAsync(SuggestSupplierInvoiceNumberQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var number = await purchases.NextSupplierInvoiceReferenceAsync(branch.Value, ct);
        if (query.ExcludeInvoiceId.HasValue
            && await purchases.SupplierInvoiceNumberExistsAsync(branch.Value, number, query.ExcludeInvoiceId, ct))
        {
            number = await purchases.NextSupplierInvoiceReferenceAsync(branch.Value, ct);
        }

        return number;
    }
}

public sealed record GetSupplierQuery(long Id, long? BranchId) : IQuery<Result<SupplierDetailDto>>;

internal sealed class GetSupplierQueryHandler(IUnitOfWork uow, IPurchasesDataAccess data, ICurrentUser user)
    : IQueryHandler<GetSupplierQuery, Result<SupplierDetailDto>>
{
    public async Task<Result<SupplierDetailDto>> HandleAsync(GetSupplierQuery query, CancellationToken ct)
    {
        var supplier = await uow.Repository<Supplier>().QueryNoTracking()
            .FirstOrDefaultAsync(s => s.Id == query.Id, ct);
        if (supplier is null) return Error.NotFound("Supplier.NotFound", "المورد غير موجود");

        var branch = BranchResolver.Resolve(user, query.BranchId);
        decimal balance = 0, credit = 0;
        if (branch.IsSuccess)
        {
            balance = await data.GetSupplierBalanceAsync(supplier.Id, branch.Value, ct);
            var account = await uow.Repository<SupplierBranchAccount>().QueryNoTracking()
                .FirstOrDefaultAsync(a => a.SupplierId == supplier.Id && a.BranchId == branch.Value, ct);
            credit = account?.CreditLimit ?? 0;
        }

        return new SupplierDetailDto(
            supplier.Id, supplier.PublicId, supplier.Code, supplier.Name, supplier.NameAr,
            supplier.ContactPerson, supplier.Phone, supplier.Email, supplier.TaxNumber,
            supplier.PaymentTermsDays, supplier.Notes, supplier.IsActive, balance, credit, supplier.CreatedAt);
    }
}

public sealed record ListPurchaseInvoicesQuery(
    PagedRequest Request, long? BranchId, long? SupplierId, DateOnly? DateFrom, DateOnly? DateTo, byte? Status,
    bool OutstandingOnly = false,
    bool OverdueOnly = false,
    bool DueTodayOnly = false,
    bool DueSoonOnly = false,
    string? AgingBucket = null)
    : IQuery<PagedResult<PurchaseInvoiceListItemDto>>;

internal sealed class ListPurchaseInvoicesQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<ListPurchaseInvoicesQuery, PagedResult<PurchaseInvoiceListItemDto>>
{
    private static IQueryable<PurchaseInvoice> ApplyOpenApFilter(IQueryable<PurchaseInvoice> q) =>
        q.Where(i =>
            (i.Status == PurchaseInvoiceStatus.Posted || i.Status == PurchaseInvoiceStatus.PartiallyPaid) &&
            i.GrandTotal - i.PaidAmount > 0.01m);

    private static IQueryable<PurchaseInvoice> ApplyAgingBucketFilter(
        IQueryable<PurchaseInvoice> q, string bucket, DateOnly today) =>
        bucket switch
        {
            "current" => q.Where(i => i.DueDate.HasValue && i.DueDate.Value >= today),
            "no-date" => q.Where(i => !i.DueDate.HasValue),
            "1-30" => q.Where(i => i.DueDate.HasValue && i.DueDate.Value < today
                && today.DayNumber - i.DueDate.Value.DayNumber <= 30),
            "31-60" => q.Where(i => i.DueDate.HasValue && i.DueDate.Value < today
                && today.DayNumber - i.DueDate.Value.DayNumber >= 31
                && today.DayNumber - i.DueDate.Value.DayNumber <= 60),
            "61-90" => q.Where(i => i.DueDate.HasValue && i.DueDate.Value < today
                && today.DayNumber - i.DueDate.Value.DayNumber >= 61
                && today.DayNumber - i.DueDate.Value.DayNumber <= 90),
            "90+" => q.Where(i => i.DueDate.HasValue && i.DueDate.Value < today
                && today.DayNumber - i.DueDate.Value.DayNumber > 90),
            _ => q,
        };

    public async Task<PagedResult<PurchaseInvoiceListItemDto>> HandleAsync(ListPurchaseInvoicesQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return new PagedResult<PurchaseInvoiceListItemDto>([], 1, 20, 0);

        var req = query.Request;
        var q = uow.Repository<PurchaseInvoice>().QueryNoTracking()
            .Where(i => i.BranchId == branch.Value);

        if (query.SupplierId.HasValue) q = q.Where(i => i.SupplierId == query.SupplierId.Value);
        if (query.DateFrom.HasValue) q = q.Where(i => i.InvoiceDate >= query.DateFrom.Value);
        if (query.DateTo.HasValue) q = q.Where(i => i.InvoiceDate <= query.DateTo.Value);
        if (query.Status.HasValue) q = q.Where(i => (byte)i.Status == query.Status.Value);

        var today = AppDates.Today;
        if (query.OutstandingOnly)
            q = ApplyOpenApFilter(q);
        if (query.OverdueOnly)
            q = ApplyOpenApFilter(q).Where(i => i.DueDate.HasValue && i.DueDate.Value < today);
        if (query.DueTodayOnly)
            q = ApplyOpenApFilter(q).Where(i => i.DueDate.HasValue && i.DueDate.Value == today);
        if (query.DueSoonOnly)
        {
            var soon = today.AddDays(3);
            q = ApplyOpenApFilter(q).Where(i => i.DueDate.HasValue && i.DueDate.Value >= today && i.DueDate.Value <= soon);
        }
        if (!string.IsNullOrWhiteSpace(query.AgingBucket))
        {
            q = ApplyOpenApFilter(q);
            q = ApplyAgingBucketFilter(q, query.AgingBucket.Trim(), today);
        }

        if (!string.IsNullOrWhiteSpace(req.Search))
        {
            var s = req.Search.Trim();
            q = q.Where(i =>
                EF.Functions.Like(i.InvoiceNumber, $"%{s}%") ||
                (i.SupplierInvoiceNumber != null && EF.Functions.Like(i.SupplierInvoiceNumber, $"%{s}%")) ||
                EF.Functions.Like(i.Supplier.Name, $"%{s}%") ||
                (i.Supplier.NameAr != null && EF.Functions.Like(i.Supplier.NameAr, $"%{s}%")));
        }

        var total = await q.LongCountAsync(ct);
        var raw = await q
            .Include(i => i.Supplier)
            .OrderByDescending(i => i.InvoiceDate)
            .Skip(req.Skip).Take(req.SafePageSize)
            .Select(i => new
            {
                i.Id,
                i.PublicId,
                i.InvoiceNumber,
                i.SupplierInvoiceNumber,
                i.SupplierId,
                SupplierName = i.Supplier.NameAr ?? i.Supplier.Name,
                i.InvoiceDate,
                i.DueDate,
                Status = (byte)i.Status,
                i.GrandTotal,
                i.PaidAmount,
                i.AttachmentUrl,
            })
            .ToListAsync(ct);

        var ids = raw.Select(i => i.Id).ToList();
        var returnedByInvoice = ids.Count == 0
            ? new Dictionary<long, decimal>()
            : await uow.Repository<PurchaseReturn>().QueryNoTracking()
                .Where(r => ids.Contains(r.OriginalInvoiceId))
                .GroupBy(r => r.OriginalInvoiceId)
                .Select(g => new { InvoiceId = g.Key, Total = g.Sum(x => x.GrandTotal) })
                .ToDictionaryAsync(x => x.InvoiceId, x => x.Total, ct);

        var items = raw.Select(i =>
        {
            returnedByInvoice.TryGetValue(i.Id, out var returned);
            var balanceDue = i.Status == (byte)PurchaseInvoiceStatus.Draft
                ? 0m
                : i.GrandTotal - i.PaidAmount - returned;
            return new PurchaseInvoiceListItemDto(
                i.Id, i.PublicId, i.InvoiceNumber, i.SupplierInvoiceNumber,
                i.SupplierId, i.SupplierName, i.InvoiceDate, i.DueDate, i.Status,
                i.GrandTotal, i.PaidAmount, balanceDue, i.AttachmentUrl);
        }).ToList();

        return new PagedResult<PurchaseInvoiceListItemDto>(items, req.SafePage, req.SafePageSize, total);
    }
}

public sealed record GetPurchaseInvoiceQuery(long Id) : IQuery<Result<PurchaseInvoiceDetailDto>>;

internal sealed class GetPurchaseInvoiceQueryHandler(IUnitOfWork uow, IPurchasesDataAccess purchases)
    : IQueryHandler<GetPurchaseInvoiceQuery, Result<PurchaseInvoiceDetailDto>>
{
    public async Task<Result<PurchaseInvoiceDetailDto>> HandleAsync(GetPurchaseInvoiceQuery query, CancellationToken ct)
    {
        var invoice = await uow.Repository<PurchaseInvoice>().QueryNoTracking()
            .Include(i => i.Supplier)
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == query.Id, ct);
        if (invoice is null) return Error.NotFound("Purchase.NotFound", "فاتورة الشراء غير موجودة");

        var productIds = invoice.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await uow.Repository<Product>().QueryNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var returnedQty = await purchases.GetReturnedQuantitiesByLineAsync(invoice.Id, ct);
        var returnedTotal = await purchases.GetReturnedTotalByInvoiceAsync(invoice.Id, ct);

        var payments = await uow.Repository<Payment>().QueryNoTracking()
            .Include(p => p.PaymentMethod)
            .Where(p => p.Allocations.Any(a => a.DocumentType == "purchase_invoice" && a.DocumentId == invoice.Id))
            .Select(p => new PurchasePaymentDto(
                p.Id, p.PaymentNumber, p.PaymentMethod.NameAr ?? p.PaymentMethod.Name,
                p.Amount, p.PaymentDate, p.ReferenceNumber, p.JournalEntryId, (byte)p.PaymentType))
            .ToListAsync(ct);

        var returns = await uow.Repository<PurchaseReturn>().QueryNoTracking()
            .Where(r => r.OriginalInvoiceId == invoice.Id)
            .OrderByDescending(r => r.ReturnDate)
            .Select(r => new PurchaseReturnSummaryDto(
                r.Id, r.ReturnNumber, r.ReturnDate, r.GrandTotal, r.Reason, r.JournalEntryId))
            .ToListAsync(ct);

        var relatedLedgers = await PurchaseInvoiceLineMovementResolver.LoadRelatedLedgersAsync(
            uow, invoice, ct);
        var usedLedgerIds = new HashSet<long>();

        var lines = invoice.Lines.OrderBy(l => l.LineNumber).Select(l =>
        {
            products.TryGetValue(l.ProductId, out var p);
            returnedQty.TryGetValue(l.Id, out var returned);
            var returnable = Math.Max(0, l.Quantity - returned);

            var (movement, resolvedLedgerId) = PurchaseInvoiceLineMovementResolver.Resolve(
                l, relatedLedgers, usedLedgerIds);
            if (resolvedLedgerId.HasValue)
                usedLedgerIds.Add(resolvedLedgerId.Value);

            return new PurchaseInvoiceLineDto(
                l.Id, l.LineNumber, l.ProductId, ProductDisplayName.Choose(p?.Name, p?.NameAr), p?.Sku,
                l.Quantity, l.UnitCost, l.TaxRate, l.TaxAmount, l.LineTotal,
                returnable, resolvedLedgerId, l.PoLineId, l.GrnLineId, movement);
        }).ToList();

        string? orderNumber = null;
        if (invoice.PurchaseOrderId.HasValue)
            orderNumber = await uow.Repository<PurchaseOrder>().QueryNoTracking()
                .Where(o => o.Id == invoice.PurchaseOrderId.Value)
                .Select(o => o.OrderNumber)
                .FirstOrDefaultAsync(ct);

        string? grnNumber = null;
        if (invoice.GoodsReceiptId.HasValue)
            grnNumber = await uow.Repository<GoodsReceiptNote>().QueryNoTracking()
                .Where(g => g.Id == invoice.GoodsReceiptId.Value)
                .Select(g => g.GrnNumber)
                .FirstOrDefaultAsync(ct);

        ThreeWayMatchReportDto? match = null;
        if (invoice.PurchaseOrderId.HasValue)
            match = await ThreeWayMatchBuilder.BuildAsync(
                uow, purchases, invoice.PurchaseOrderId.Value, invoice.GoodsReceiptId, invoice.Id, ct);

        var balanceDue = invoice.Status == PurchaseInvoiceStatus.Draft
            ? 0m
            : invoice.GrandTotal - invoice.PaidAmount - returnedTotal;

        var supplierCreditAmount = balanceDue < -0.01m ? Math.Abs(balanceDue) : 0m;

        return new PurchaseInvoiceDetailDto(
            invoice.Id, invoice.PublicId, invoice.InvoiceNumber, invoice.SupplierInvoiceNumber,
            invoice.SupplierId, SupplierDisplay.Name(invoice.Supplier.Name, invoice.Supplier.NameAr), invoice.BranchId, (byte)invoice.Status,
            invoice.InvoiceDate, invoice.DueDate,
            invoice.Subtotal, invoice.TaxAmount, invoice.GrandTotal, invoice.PaidAmount,
            balanceDue,
            supplierCreditAmount,
            invoice.AttachmentUrl, invoice.Notes, invoice.PostedAt, invoice.CreatedAt,
            invoice.JournalEntryId,
            invoice.PurchaseOrderId, orderNumber, invoice.GoodsReceiptId, grnNumber,
            lines, payments, returns, match);
    }
}

internal static class PurchaseInvoiceLineMovementResolver
{
    public static async Task<List<InventoryLedgerEntry>> LoadRelatedLedgersAsync(
        IUnitOfWork uow, PurchaseInvoice invoice, CancellationToken ct)
    {
        var q = uow.Repository<InventoryLedgerEntry>().QueryNoTracking()
            .Where(e => e.BranchId == invoice.BranchId);

        q = q.Where(e =>
            (e.ReferenceType == "purchase_invoice" && e.ReferenceId == invoice.Id) ||
            (invoice.GoodsReceiptId.HasValue &&
             e.ReferenceType == "goods_receipt" && e.ReferenceId == invoice.GoodsReceiptId.Value));

        var related = await q.ToListAsync(ct);

        var lineLedgerIds = invoice.Lines
            .Where(l => l.InventoryLedgerId.HasValue)
            .Select(l => l.InventoryLedgerId!.Value)
            .Except(related.Select(e => e.Id))
            .Distinct()
            .ToList();

        if (lineLedgerIds.Count > 0)
        {
            var extras = await uow.Repository<InventoryLedgerEntry>().QueryNoTracking()
                .Where(e => lineLedgerIds.Contains(e.Id))
                .ToListAsync(ct);
            related.AddRange(extras);
        }

        return related;
    }

    public static (PurchaseLineInventoryMovementDto? Movement, long? LedgerId) Resolve(
        PurchaseInvoiceLine line, List<InventoryLedgerEntry> relatedLedgers, HashSet<long> usedLedgerIds)
    {
        var byId = relatedLedgers.ToDictionary(e => e.Id);

        if (line.InventoryLedgerId.HasValue &&
            byId.TryGetValue(line.InventoryLedgerId.Value, out var direct) &&
            !usedLedgerIds.Contains(direct.Id))
            return (ToDto(direct), direct.Id);

        var invoiceLineMatch = relatedLedgers.FirstOrDefault(e =>
            !usedLedgerIds.Contains(e.Id) &&
            e.ReferenceType == "purchase_invoice" &&
            e.ReferenceLineId == line.Id &&
            e.ProductId == line.ProductId);
        if (invoiceLineMatch is not null)
            return (ToDto(invoiceLineMatch), invoiceLineMatch.Id);

        if (line.GrnLineId.HasValue)
        {
            var grnLineMatch = relatedLedgers.FirstOrDefault(e =>
                !usedLedgerIds.Contains(e.Id) &&
                e.ReferenceType == "goods_receipt" &&
                e.ReferenceLineId == line.GrnLineId.Value &&
                e.ProductId == line.ProductId);
            if (grnLineMatch is not null)
                return (ToDto(grnLineMatch), grnLineMatch.Id);
        }

        var productMatches = relatedLedgers
            .Where(e => e.ProductId == line.ProductId && !usedLedgerIds.Contains(e.Id))
            .OrderByDescending(e => e.OccurredAt)
            .ToList();

        var qtyMatch = productMatches.FirstOrDefault(e => e.QuantityDelta == line.Quantity);
        if (qtyMatch is not null)
            return (ToDto(qtyMatch), qtyMatch.Id);

        var fallback = productMatches.FirstOrDefault();
        if (fallback is not null)
            return (ToDto(fallback), fallback.Id);

        return (null, line.InventoryLedgerId);
    }

    private static PurchaseLineInventoryMovementDto ToDto(InventoryLedgerEntry entry) =>
        new(entry.Id, (byte)entry.TransactionType, entry.ReferenceType, entry.ReferenceId,
            entry.QuantityDelta, entry.UnitCost, entry.QuantityAfter, entry.WacAfter, entry.OccurredAt);
}

public sealed record GetPurchaseReportQuery(long? BranchId, DateOnly? From, DateOnly? To)
    : IQuery<Result<PurchaseReportDto>>;

internal sealed class GetPurchaseReportQueryHandler(IPurchasesDataAccess data, ICurrentUser user)
    : IQueryHandler<GetPurchaseReportQuery, Result<PurchaseReportDto>>
{
    public async Task<Result<PurchaseReportDto>> HandleAsync(GetPurchaseReportQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;
        var to = query.To ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var from = query.From ?? to.AddDays(-30);
        return await data.GetPurchaseReportAsync(branch.Value, from, to, ct);
    }
}

public sealed record ListSupplierPurchaseHistoryQuery(long SupplierId, PagedRequest Request, long? BranchId)
    : IQuery<PagedResult<PurchaseInvoiceListItemDto>>;

internal sealed class ListSupplierPurchaseHistoryQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<ListSupplierPurchaseHistoryQuery, PagedResult<PurchaseInvoiceListItemDto>>
{
    public async Task<PagedResult<PurchaseInvoiceListItemDto>> HandleAsync(ListSupplierPurchaseHistoryQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return new PagedResult<PurchaseInvoiceListItemDto>([], 1, 20, 0);

        return await new ListPurchaseInvoicesQueryHandler(uow, user).HandleAsync(
            new ListPurchaseInvoicesQuery(query.Request, branch.Value, query.SupplierId, null, null, null), ct);
    }
}

public sealed record GetApAgingQuery(long? BranchId) : IQuery<ApAgingReportDto>;

internal sealed class GetApAgingQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<GetApAgingQuery, ApAgingReportDto>
{
    public async Task<ApAgingReportDto> HandleAsync(GetApAgingQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return new ApAgingReportDto([], 0, 0, 0);

        var today = AppDates.Today;
        var invoices = await uow.Repository<PurchaseInvoice>().QueryNoTracking()
            .Where(i => i.BranchId == branch.Value)
            .Where(i => i.Status != PurchaseInvoiceStatus.Void && i.Status != PurchaseInvoiceStatus.Draft)
            .Select(i => new { i.Id, i.GrandTotal, i.PaidAmount, i.DueDate })
            .ToListAsync(ct);

        var returnedByInvoice = invoices.Count == 0
            ? new Dictionary<long, decimal>()
            : await uow.Repository<PurchaseReturn>().QueryNoTracking()
                .Where(r => invoices.Select(x => x.Id).Contains(r.OriginalInvoiceId))
                .GroupBy(r => r.OriginalInvoiceId)
                .Select(g => new { InvoiceId = g.Key, Total = g.Sum(x => x.GrandTotal) })
                .ToDictionaryAsync(x => x.InvoiceId, x => x.Total, ct);

        var open = new List<(decimal Balance, DateOnly? DueDate)>();
        foreach (var inv in invoices)
        {
            returnedByInvoice.TryGetValue(inv.Id, out var returned);
            var balance = inv.GrandTotal - returned - inv.PaidAmount;
            if (balance <= 0.01m) continue;
            open.Add((balance, inv.DueDate));
        }

        var buckets = new Dictionary<string, (string Label, int Count, decimal Total)>
        {
            ["current"] = ("ضمن الموعد", 0, 0),
            ["1-30"] = ("متأخرة حتى 30 يوم", 0, 0),
            ["31-60"] = ("متأخرة 31–60 يوم", 0, 0),
            ["61-90"] = ("متأخرة 61–90 يوم", 0, 0),
            ["90+"] = ("متأخرة أكثر من 90 يوم", 0, 0),
            ["no-date"] = ("بدون تاريخ استحقاق", 0, 0),
        };

        var overdueCount = 0;
        foreach (var inv in open)
        {
            var key = BucketKey(today, inv.DueDate);
            var b = buckets[key];
            buckets[key] = (b.Label, b.Count + 1, b.Total + inv.Balance);
            if (inv.DueDate.HasValue && inv.DueDate.Value < today) overdueCount++;
        }

        var ordered = new[] { "current", "1-30", "31-60", "61-90", "90+", "no-date" }
            .Select(k =>
            {
                var b = buckets[k];
                return new ApAgingBucketDto(k, b.Label, b.Count, b.Total);
            })
            .Where(b => b.InvoiceCount > 0)
            .ToList();

        return new ApAgingReportDto(ordered, open.Sum(i => i.Balance), open.Count, overdueCount);
    }

    private static string BucketKey(DateOnly today, DateOnly? dueDate)
    {
        if (!dueDate.HasValue) return "no-date";
        if (dueDate.Value >= today) return "current";
        var days = today.DayNumber - dueDate.Value.DayNumber;
        return days switch
        {
            <= 30 => "1-30",
            <= 60 => "31-60",
            <= 90 => "61-90",
            _ => "90+",
        };
    }
}

public sealed record GetSupplierCreditQuery(long SupplierId, long? BranchId)
    : IQuery<Result<SupplierCreditDto>>;

internal sealed class GetSupplierCreditQueryHandler(
    IUnitOfWork uow, IPurchasesDataAccess purchases, IAccountingDataAccess accounting, ICurrentUser user)
    : IQueryHandler<GetSupplierCreditQuery, Result<SupplierCreditDto>>
{
    public async Task<Result<SupplierCreditDto>> HandleAsync(GetSupplierCreditQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var supplier = await uow.Repository<Supplier>().GetByIdAsync(query.SupplierId, ct);
        if (supplier is null) return Error.NotFound("Supplier.NotFound", "المورد غير موجود");

        var branchBalance = await purchases.GetSupplierBalanceAsync(query.SupplierId, branch.Value, ct);
        var glBalance = await accounting.GetSupplierBalanceFromGlAsync(query.SupplierId, branch.Value, ct);
        var available = await purchases.GetSupplierApplicableCreditAsync(query.SupplierId, branch.Value, ct);

        return new SupplierCreditDto(query.SupplierId, branchBalance, glBalance, available);
    }
}
