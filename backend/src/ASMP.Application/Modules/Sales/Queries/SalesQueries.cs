using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Sales.Dtos;
using ASMP.Domain.Common;
using ASMP.Domain.Customers;
using ASMP.Domain.Sales;
using ASMP.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Sales.Queries;

public sealed record ListSalesInvoicesQuery(
    PagedRequest Request,
    long? BranchId,
    DateOnly? DateFrom,
    DateOnly? DateTo,
    byte? Status,
    byte? InvoiceType,
    byte? PaymentStatus,
    long? CustomerId,
    long? VehicleId,
    bool OutstandingOnly = false,
    bool OverdueOnly = false,
    bool DueTodayOnly = false,
    byte? PaymentMethodId = null)
    : IQuery<PagedResult<SalesInvoiceListItemDto>>;

internal sealed class ListSalesInvoicesQueryHandler(IUnitOfWork uow, IPosDataAccess posData, ICurrentUser user)
    : IQueryHandler<ListSalesInvoicesQuery, PagedResult<SalesInvoiceListItemDto>>
{
    private static IQueryable<SalesInvoice> ApplyOpenBalanceFilter(IQueryable<SalesInvoice> q) =>
        q.Where(i =>
            (i.PaymentStatus == InvoicePaymentStatus.Unpaid || i.PaymentStatus == InvoicePaymentStatus.Partial) &&
            i.Status != InvoiceStatus.Void &&
            i.Status != InvoiceStatus.Returned &&
            i.GrandTotal - i.PaidAmount > 0.01m);

    /// <summary>
    /// Hides orphan full-credit POS invoices superseded within minutes by a partial cash+credit checkout
    /// for the same customer, amount, and day (accidental double checkout).
    /// </summary>
    private IQueryable<SalesInvoice> ExcludeSupersededPosCreditDuplicates(IQueryable<SalesInvoice> q)
    {
        var all = uow.Repository<SalesInvoice>().QueryNoTracking();
        return q.Where(i =>
            i.PaymentStatus != InvoicePaymentStatus.Unpaid ||
            i.PaidAmount > 0.01m ||
            i.InvoiceType != InvoiceType.Pos ||
            !all.Any(other =>
                other.Id != i.Id &&
                other.InvoiceType == InvoiceType.Pos &&
                other.CustomerId == i.CustomerId &&
                other.GrandTotal == i.GrandTotal &&
                other.InvoiceDate == i.InvoiceDate &&
                other.PaymentStatus == InvoicePaymentStatus.Partial &&
                other.PaidAmount > 0.01m &&
                other.CreatedAt > i.CreatedAt &&
                other.CreatedAt <= i.CreatedAt.AddMinutes(10)));
    }

    public async Task<PagedResult<SalesInvoiceListItemDto>> HandleAsync(ListSalesInvoicesQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return new PagedResult<SalesInvoiceListItemDto>([], 1, 20, 0);

        var req = query.Request;
        var q = uow.Repository<SalesInvoice>().QueryNoTracking()
            .Where(i => i.BranchId == branch.Value)
            .Where(i => !(i.Status == InvoiceStatus.Draft && i.InvoiceType == InvoiceType.Pos));

        if (query.DateFrom.HasValue) q = q.Where(i => i.InvoiceDate >= query.DateFrom.Value);
        if (query.DateTo.HasValue) q = q.Where(i => i.InvoiceDate <= query.DateTo.Value);
        if (query.Status.HasValue) q = q.Where(i => (byte)i.Status == query.Status.Value);
        if (query.InvoiceType.HasValue) q = q.Where(i => (byte)i.InvoiceType == query.InvoiceType.Value);
        if (query.PaymentStatus.HasValue) q = q.Where(i => (byte)i.PaymentStatus == query.PaymentStatus.Value);
        if (query.CustomerId.HasValue) q = q.Where(i => i.CustomerId == query.CustomerId.Value);
        if (query.VehicleId.HasValue) q = q.Where(i => i.VehicleId == query.VehicleId.Value);

        var today = AppDates.Today;
        if (query.OutstandingOnly)
            q = ApplyOpenBalanceFilter(q);
        if (query.OverdueOnly)
            q = ApplyOpenBalanceFilter(q).Where(i => i.DueDate.HasValue && i.DueDate.Value < today);
        if (query.DueTodayOnly)
            q = ApplyOpenBalanceFilter(q).Where(i => i.DueDate.HasValue && i.DueDate.Value == today);

        q = ExcludeSupersededPosCreditDuplicates(q);

        if (query.PaymentMethodId.HasValue)
        {
            var methods = await posData.ListPaymentMethodsAsync(ct);
            var method = methods.FirstOrDefault(m => m.Id == query.PaymentMethodId.Value);
            if (method?.Code == "Credit")
            {
                q = q.Where(i =>
                    i.GrandTotal - i.PaidAmount > 0.01m &&
                    i.Status != InvoiceStatus.Void &&
                    i.Status != InvoiceStatus.Returned);
            }
            else
            {
                var methodId = query.PaymentMethodId.Value;
                q = q.Where(i => uow.Repository<Payment>().QueryNoTracking()
                    .Any(p => p.PaymentMethodId == methodId &&
                        p.Allocations.Any(a =>
                            a.DocumentType == "sales_invoice" && a.DocumentId == i.Id)));
            }
        }

        if (!string.IsNullOrWhiteSpace(req.Search))
        {
            var s = req.Search.Trim();
            var pattern = $"%{s}%";
            var searchCustomerIds = await uow.Repository<Customer>().QueryNoTracking()
                .Where(c =>
                    EF.Functions.Like(c.DisplayName, pattern) ||
                    (c.DisplayNameAr != null && EF.Functions.Like(c.DisplayNameAr, pattern)) ||
                    (c.Phone != null && EF.Functions.Like(c.Phone, pattern)))
                .Select(c => c.Id)
                .ToListAsync(ct);
            var searchVehicleIds = await uow.Repository<Vehicle>().QueryNoTracking()
                .Where(v => EF.Functions.Like(v.PlateNumber, pattern))
                .Select(v => v.Id)
                .ToListAsync(ct);

            q = q.Where(i =>
                EF.Functions.Like(i.InvoiceNumber, pattern) ||
                (i.Notes != null && EF.Functions.Like(i.Notes, pattern)) ||
                (searchCustomerIds.Count > 0 && i.CustomerId.HasValue && searchCustomerIds.Contains(i.CustomerId.Value)) ||
                (searchVehicleIds.Count > 0 && i.VehicleId.HasValue && searchVehicleIds.Contains(i.VehicleId.Value)));
        }

        var total = await q.LongCountAsync(ct);
        var rows = await q
            .OrderByDescending(i => i.InvoiceDate)
            .ThenByDescending(i => i.Id)
            .Skip(req.Skip).Take(req.SafePageSize)
            .Select(i => new
            {
                i.Id,
                i.PublicId,
                i.InvoiceNumber,
                InvoiceType = (byte)i.InvoiceType,
                Status = (byte)i.Status,
                PaymentStatus = (byte)i.PaymentStatus,
                i.InvoiceDate,
                i.CustomerId,
                i.VehicleId,
                i.GrandTotal,
                i.PaidAmount,
                i.DueDate,
                i.CreatedAt,
            })
            .ToListAsync(ct);

        var customerIds = rows.Where(r => r.CustomerId.HasValue).Select(r => r.CustomerId!.Value).Distinct().ToList();
        var vehicleIds = rows.Where(r => r.VehicleId.HasValue).Select(r => r.VehicleId!.Value).Distinct().ToList();

        var customerRows = customerIds.Count == 0
            ? []
            : await uow.Repository<Customer>().QueryNoTracking()
                .Where(c => customerIds.Contains(c.Id))
                .Select(c => new { c.Id, c.DisplayName, c.DisplayNameAr })
                .ToListAsync(ct);
        var customers = customerRows.ToDictionary(
            c => c.Id,
            c => CustomerDisplayName.Choose(c.DisplayName, c.DisplayNameAr));

        var vehicles = vehicleIds.Count == 0
            ? new Dictionary<long, string>()
            : await uow.Repository<Vehicle>().QueryNoTracking()
                .Where(v => vehicleIds.Contains(v.Id))
                .ToDictionaryAsync(v => v.Id, v => v.PlateNumber, ct);

        var invoiceIds = rows.Select(r => r.Id).ToList();
        var paymentNamesRaw = invoiceIds.Count == 0
            ? []
            : await uow.Repository<PaymentAllocation>().QueryNoTracking()
                .Where(a => a.DocumentType == "sales_invoice" && invoiceIds.Contains(a.DocumentId))
                .Select(a => new
                {
                    a.DocumentId,
                    Name = a.Payment.PaymentMethod.NameAr ?? a.Payment.PaymentMethod.Name,
                })
                .ToListAsync(ct);

        var paymentNamesByInvoice = paymentNamesRaw
            .GroupBy(x => x.DocumentId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Name).Distinct().ToList());

        var items = rows.Select(r =>
        {
            customers.TryGetValue(r.CustomerId ?? 0, out var cn);
            vehicles.TryGetValue(r.VehicleId ?? 0, out var plate);
            var balance = r.GrandTotal - r.PaidAmount;
            paymentNamesByInvoice.TryGetValue(r.Id, out var methodNames);
            var summaryParts = methodNames?.ToList() ?? [];
            if (balance > 0.01m && !summaryParts.Contains("آجل"))
                summaryParts.Add("آجل");
            var paymentSummary = summaryParts.Count > 0 ? string.Join(" + ", summaryParts) : null;

            return new SalesInvoiceListItemDto(
                r.Id, r.PublicId, r.InvoiceNumber, r.InvoiceType, r.Status, r.PaymentStatus,
                r.InvoiceDate, r.CustomerId, r.VehicleId,
                r.CustomerId.HasValue ? cn : null, r.VehicleId.HasValue ? plate : null,
                r.GrandTotal, r.PaidAmount, balance, r.DueDate, paymentSummary, r.CreatedAt);
        }).ToList();

        return new PagedResult<SalesInvoiceListItemDto>(items, req.SafePage, req.SafePageSize, total);
    }
}

public sealed record GetSalesInvoiceQuery(long Id) : IQuery<Result<SalesInvoiceDetailDto>>;

internal sealed class GetSalesInvoiceQueryHandler(IUnitOfWork uow, ISalesDataAccess salesData)
    : IQueryHandler<GetSalesInvoiceQuery, Result<SalesInvoiceDetailDto>>
{
    public async Task<Result<SalesInvoiceDetailDto>> HandleAsync(GetSalesInvoiceQuery query, CancellationToken ct)
    {
        var invoice = await uow.Repository<SalesInvoice>().QueryNoTracking()
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == query.Id, ct);
        if (invoice is null) return Error.NotFound("Invoice.NotFound", "الفاتورة غير موجودة");

        string? customerName = null;
        if (invoice.CustomerId.HasValue)
            customerName = await uow.Repository<Customer>().QueryNoTracking()
                .Where(c => c.Id == invoice.CustomerId)
                .Select(c => c.DisplayName)
                .FirstOrDefaultAsync(ct);

        string? plate = null;
        if (invoice.VehicleId.HasValue)
            plate = await uow.Repository<Vehicle>().QueryNoTracking()
                .Where(v => v.Id == invoice.VehicleId)
                .Select(v => v.PlateNumber)
                .FirstOrDefaultAsync(ct);

        var returnedQty = await salesData.GetReturnedQuantitiesByLineAsync(invoice.Id, ct);

        var payments = await uow.Repository<Payment>().QueryNoTracking()
            .Include(p => p.PaymentMethod)
            .Where(p => p.Allocations.Any(a => a.DocumentType == "sales_invoice" && a.DocumentId == invoice.Id))
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new SalesPaymentDto(
                p.Id, p.PaymentNumber, p.PaymentMethod.Name, p.PaymentMethod.NameAr,
                p.Amount, p.PaymentDate, p.ReferenceNumber, p.CreatedAt))
            .ToListAsync(ct);

        var returns = await uow.Repository<SalesReturn>().QueryNoTracking()
            .Where(r => r.OriginalInvoiceId == invoice.Id)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new SalesReturnSummaryDto(
                r.Id, r.PublicId, r.ReturnNumber, r.ReturnDate, r.GrandTotal, r.Reason, (byte)r.Status))
            .ToListAsync(ct);

        var lines = invoice.Lines.OrderBy(l => l.LineNumber).Select(l =>
        {
            returnedQty.TryGetValue(l.Id, out var ret);
            return new SalesInvoiceLineDto(
                l.Id, l.LineNumber, l.ProductId, l.Description, l.Quantity, l.UnitPrice,
                l.DiscountAmount, l.TaxRate, l.TaxAmount, l.LineTotal, ret,
                Math.Max(0, l.Quantity - ret));
        }).ToList();

        return new SalesInvoiceDetailDto(
            invoice.Id, invoice.PublicId, invoice.InvoiceNumber,
            (byte)invoice.InvoiceType, (byte)invoice.Status, (byte)invoice.PaymentStatus,
            invoice.BranchId, invoice.CustomerId, customerName, invoice.VehicleId, plate,
            invoice.InvoiceDate, invoice.DueDate,
            invoice.Subtotal, invoice.DiscountAmount, invoice.TaxAmount,
            invoice.GrandTotal, invoice.PaidAmount, invoice.GrandTotal - invoice.PaidAmount,
            invoice.Notes, invoice.PostedAt, invoice.CreatedAt,
            lines, payments, returns, invoice.ServiceOrderId);
    }
}

public sealed record ListSalesPaymentsQuery(
    PagedRequest Request,
    long? BranchId,
    long? CustomerId,
    DateOnly? DateFrom,
    DateOnly? DateTo,
    byte? PaymentMethodId)
    : IQuery<PagedResult<SalesPaymentListItemDto>>;

internal sealed class ListSalesPaymentsQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<ListSalesPaymentsQuery, PagedResult<SalesPaymentListItemDto>>
{
    public async Task<PagedResult<SalesPaymentListItemDto>> HandleAsync(ListSalesPaymentsQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return new PagedResult<SalesPaymentListItemDto>([], 1, 20, 0);

        var req = query.Request;
        var q = uow.Repository<Payment>().QueryNoTracking()
            .Where(p => p.BranchId == branch.Value && p.PaymentType == PaymentType.CustomerReceipt);

        if (query.CustomerId.HasValue) q = q.Where(p => p.CustomerId == query.CustomerId.Value);
        if (query.DateFrom.HasValue) q = q.Where(p => p.PaymentDate >= query.DateFrom.Value);
        if (query.DateTo.HasValue) q = q.Where(p => p.PaymentDate <= query.DateTo.Value);
        if (query.PaymentMethodId.HasValue) q = q.Where(p => p.PaymentMethodId == query.PaymentMethodId.Value);

        if (!string.IsNullOrWhiteSpace(req.Search))
        {
            var s = req.Search.Trim();
            var pattern = $"%{s}%";
            var searchCustomerIds = await uow.Repository<Customer>().QueryNoTracking()
                .Where(c =>
                    EF.Functions.Like(c.DisplayName, pattern) ||
                    (c.DisplayNameAr != null && EF.Functions.Like(c.DisplayNameAr, pattern)) ||
                    (c.Phone != null && EF.Functions.Like(c.Phone, pattern)))
                .Select(c => c.Id)
                .ToListAsync(ct);

            q = q.Where(p =>
                EF.Functions.Like(p.PaymentNumber, pattern) ||
                (p.ReferenceNumber != null && EF.Functions.Like(p.ReferenceNumber, pattern)) ||
                (searchCustomerIds.Count > 0 && p.CustomerId.HasValue && searchCustomerIds.Contains(p.CustomerId.Value)));
        }

        var total = await q.LongCountAsync(ct);
        var rows = await q
            .Include(p => p.PaymentMethod)
            .Include(p => p.Allocations)
            .OrderByDescending(p => p.PaymentDate)
            .Skip(req.Skip).Take(req.SafePageSize)
            .Select(p => new
            {
                p.Id,
                p.PaymentNumber,
                MethodName = p.PaymentMethod.NameAr ?? p.PaymentMethod.Name,
                p.CustomerId,
                p.Amount,
                p.PaymentDate,
                p.ReferenceNumber,
                p.CreatedAt,
                InvoiceId = p.Allocations
                    .Where(a => a.DocumentType == "sales_invoice")
                    .Select(a => (long?)a.DocumentId)
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);

        var customerIds = rows.Where(r => r.CustomerId.HasValue).Select(r => r.CustomerId!.Value).Distinct().ToList();
        var invoiceIds = rows.Where(r => r.InvoiceId.HasValue).Select(r => r.InvoiceId!.Value).Distinct().ToList();

        var customerRows = customerIds.Count == 0
            ? []
            : await uow.Repository<Customer>().QueryNoTracking()
                .Where(c => customerIds.Contains(c.Id))
                .Select(c => new { c.Id, c.DisplayName, c.DisplayNameAr })
                .ToListAsync(ct);
        var customers = customerRows.ToDictionary(
            c => c.Id,
            c => CustomerDisplayName.Choose(c.DisplayName, c.DisplayNameAr));

        var invoices = invoiceIds.Count == 0
            ? new Dictionary<long, string>()
            : await uow.Repository<SalesInvoice>().QueryNoTracking()
                .Where(i => invoiceIds.Contains(i.Id))
                .ToDictionaryAsync(i => i.Id, i => i.InvoiceNumber, ct);

        var items = rows.Select(r =>
        {
            customers.TryGetValue(r.CustomerId ?? 0, out var cn);
            invoices.TryGetValue(r.InvoiceId ?? 0, out var invNum);
            return new SalesPaymentListItemDto(
                r.Id,
                r.PaymentNumber,
                r.MethodName,
                r.CustomerId.HasValue ? cn : null,
                r.Amount,
                r.PaymentDate,
                r.ReferenceNumber,
                r.InvoiceId,
                r.InvoiceId.HasValue ? invNum : null,
                r.CreatedAt);
        }).ToList();

        return new PagedResult<SalesPaymentListItemDto>(items, req.SafePage, req.SafePageSize, total);
    }
}

public sealed record GetDailySalesReportQuery(long? BranchId, DateOnly? From, DateOnly? To)
    : IQuery<Result<DailySalesReportDto>>;

internal sealed class GetDailySalesReportQueryHandler(ISalesDataAccess salesData, ICurrentUser user)
    : IQueryHandler<GetDailySalesReportQuery, Result<DailySalesReportDto>>
{
    public async Task<Result<DailySalesReportDto>> HandleAsync(GetDailySalesReportQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var to = query.To ?? AppDates.Today;
        var from = query.From ?? to.AddDays(-30);
        if (from > to) return Error.Validation("Report.InvalidRange", "تاريخ البداية بعد النهاية");

        return await salesData.GetDailySalesReportAsync(branch.Value, from, to, ct);
    }
}

public sealed record ListInvoiceAuditQuery(long InvoiceId) : IQuery<IReadOnlyList<AuditEventDto>>;

internal sealed class ListInvoiceAuditQueryHandler(ISalesDataAccess salesData)
    : IQueryHandler<ListInvoiceAuditQuery, IReadOnlyList<AuditEventDto>>
{
    public Task<IReadOnlyList<AuditEventDto>> HandleAsync(ListInvoiceAuditQuery query, CancellationToken ct) =>
        salesData.ListAuditForInvoiceAsync(query.InvoiceId, ct);
}

public sealed record GetSalesReturnQuery(long Id) : IQuery<Result<SalesReturnDetailDto>>;

public sealed record SalesReturnDetailDto(
    long Id,
    Guid PublicId,
    string ReturnNumber,
    long OriginalInvoiceId,
    string OriginalInvoiceNumber,
    DateOnly ReturnDate,
    string? Reason,
    decimal GrandTotal,
    IReadOnlyList<SalesReturnLineDto> Lines);

internal sealed class GetSalesReturnQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetSalesReturnQuery, Result<SalesReturnDetailDto>>
{
    public async Task<Result<SalesReturnDetailDto>> HandleAsync(GetSalesReturnQuery query, CancellationToken ct)
    {
        var ret = await uow.Repository<SalesReturn>().QueryNoTracking()
            .Include(r => r.Lines)
            .Include(r => r.OriginalInvoice)
            .FirstOrDefaultAsync(r => r.Id == query.Id, ct);
        if (ret is null) return Error.NotFound("Return.NotFound", "المرتجع غير موجود");

        var lineIds = ret.Lines.Select(l => l.OriginalLineId).ToList();
        var lineDesc = await uow.Repository<SalesInvoiceLine>().QueryNoTracking()
            .Where(l => lineIds.Contains(l.Id))
            .ToDictionaryAsync(l => l.Id, l => l.Description, ct);

        return new SalesReturnDetailDto(
            ret.Id, ret.PublicId, ret.ReturnNumber, ret.OriginalInvoiceId,
            ret.OriginalInvoice.InvoiceNumber, ret.ReturnDate, ret.Reason, ret.GrandTotal,
            ret.Lines.Select(l => new SalesReturnLineDto(
                l.Id, l.OriginalLineId, lineDesc.GetValueOrDefault(l.OriginalLineId, "—"),
                l.Quantity, l.LineTotal)).ToList());
    }
}

public sealed record ListSalesReturnsQuery(
    PagedRequest Request,
    long? BranchId,
    DateOnly? DateFrom,
    DateOnly? DateTo)
    : IQuery<PagedResult<SalesReturnListItemDto>>;

internal sealed class ListSalesReturnsQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<ListSalesReturnsQuery, PagedResult<SalesReturnListItemDto>>
{
    public async Task<PagedResult<SalesReturnListItemDto>> HandleAsync(ListSalesReturnsQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return new PagedResult<SalesReturnListItemDto>([], 1, 20, 0);

        var req = query.Request;
        var q = uow.Repository<SalesReturn>().QueryNoTracking()
            .Where(r => r.BranchId == branch.Value);

        if (query.DateFrom.HasValue) q = q.Where(r => r.ReturnDate >= query.DateFrom.Value);
        if (query.DateTo.HasValue) q = q.Where(r => r.ReturnDate <= query.DateTo.Value);

        if (!string.IsNullOrWhiteSpace(req.Search))
        {
            var pattern = $"%{req.Search.Trim()}%";
            q = q.Where(r =>
                EF.Functions.Like(r.ReturnNumber, pattern) ||
                EF.Functions.Like(r.OriginalInvoice.InvoiceNumber, pattern) ||
                (r.Reason != null && EF.Functions.Like(r.Reason, pattern)));
        }

        var total = await q.LongCountAsync(ct);
        var rows = await q
            .OrderByDescending(r => r.ReturnDate)
            .ThenByDescending(r => r.Id)
            .Skip(req.Skip).Take(req.SafePageSize)
            .Select(r => new
            {
                r.Id,
                r.ReturnNumber,
                r.ReturnDate,
                r.OriginalInvoiceId,
                OriginalInvoiceNumber = r.OriginalInvoice.InvoiceNumber,
                CustomerId = r.OriginalInvoice.CustomerId,
                r.GrandTotal,
                r.Reason,
                Status = (byte)r.Status,
            })
            .ToListAsync(ct);

        var customerIds = rows.Where(r => r.CustomerId.HasValue).Select(r => r.CustomerId!.Value).Distinct().ToList();
        var customerRows = customerIds.Count == 0
            ? []
            : await uow.Repository<Customer>().QueryNoTracking()
                .Where(c => customerIds.Contains(c.Id))
                .Select(c => new { c.Id, c.DisplayName, c.DisplayNameAr })
                .ToListAsync(ct);
        var customers = customerRows.ToDictionary(
            c => c.Id,
            c => CustomerDisplayName.Choose(c.DisplayName, c.DisplayNameAr));

        var items = rows.Select(r =>
        {
            customers.TryGetValue(r.CustomerId ?? 0, out var cn);
            return new SalesReturnListItemDto(
                r.Id, r.ReturnNumber, r.ReturnDate, r.OriginalInvoiceId, r.OriginalInvoiceNumber,
                r.CustomerId.HasValue ? cn : null, r.GrandTotal, r.Reason, r.Status);
        }).ToList();

        return new PagedResult<SalesReturnListItemDto>(items, req.SafePage, req.SafePageSize, total);
    }
}

public sealed record GetReceivablesAgingQuery(long? BranchId) : IQuery<ReceivablesAgingReportDto>;

internal sealed class GetReceivablesAgingQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<GetReceivablesAgingQuery, ReceivablesAgingReportDto>
{
    public async Task<ReceivablesAgingReportDto> HandleAsync(GetReceivablesAgingQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure)
            return new ReceivablesAgingReportDto([], 0, 0, 0);

        var today = AppDates.Today;
        var open = await uow.Repository<SalesInvoice>().QueryNoTracking()
            .Where(i => i.BranchId == branch.Value)
            .Where(i => !(i.Status == InvoiceStatus.Draft && i.InvoiceType == InvoiceType.Pos))
            .Where(i =>
                (i.PaymentStatus == InvoicePaymentStatus.Unpaid || i.PaymentStatus == InvoicePaymentStatus.Partial) &&
                i.Status != InvoiceStatus.Void &&
                i.Status != InvoiceStatus.Returned &&
                i.GrandTotal - i.PaidAmount > 0.01m)
            .Select(i => new { Balance = i.GrandTotal - i.PaidAmount, i.DueDate })
            .ToListAsync(ct);

        var buckets = new Dictionary<string, (string Label, int Count, decimal Total)>
        {
            ["current"] = ("حالية", 0, 0),
            ["1-30"] = ("1–30 يوم", 0, 0),
            ["31-60"] = ("31–60 يوم", 0, 0),
            ["61-90"] = ("61–90 يوم", 0, 0),
            ["90+"] = ("أكثر من 90 يوم", 0, 0),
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
                return new ReceivablesAgingBucketDto(k, b.Label, b.Count, b.Total);
            })
            .Where(b => b.InvoiceCount > 0)
            .ToList();

        return new ReceivablesAgingReportDto(
            ordered,
            open.Sum(i => i.Balance),
            open.Count,
            overdueCount);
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

public sealed record ListBnplSettlementsQuery(
    PagedRequest Request,
    long? BranchId,
    byte? Status,
    byte? PaymentMethodId,
    DateOnly? DateFrom,
    DateOnly? DateTo)
    : IQuery<PagedResult<BnplSettlementListItemDto>>;

internal sealed class ListBnplSettlementsQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<ListBnplSettlementsQuery, PagedResult<BnplSettlementListItemDto>>
{
    public async Task<PagedResult<BnplSettlementListItemDto>> HandleAsync(
        ListBnplSettlementsQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure)
            return new PagedResult<BnplSettlementListItemDto>([], query.Request.Page, query.Request.PageSize, 0);

        var q = uow.Repository<BnplSettlement>().QueryNoTracking()
            .Where(s => s.BranchId == branch.Value);

        if (query.Status.HasValue)
            q = q.Where(s => s.Status == (BnplSettlementStatus)query.Status.Value);
        if (query.PaymentMethodId.HasValue)
            q = q.Where(s => s.PaymentMethodId == query.PaymentMethodId.Value);
        if (query.DateFrom.HasValue)
            q = q.Where(s => s.ExpectedSettlementDate >= query.DateFrom.Value);
        if (query.DateTo.HasValue)
            q = q.Where(s => s.ExpectedSettlementDate <= query.DateTo.Value);

        if (!string.IsNullOrWhiteSpace(query.Request.Search))
        {
            var term = query.Request.Search.Trim();
            q = q.Where(s =>
                s.SettlementNumber.Contains(term) ||
                s.PlatformReference.Contains(term) ||
                s.SalesInvoice.InvoiceNumber.Contains(term));
        }

        var total = await q.LongCountAsync(ct);
        var rows = await q
            .OrderByDescending(s => s.CreatedAt)
            .Skip(query.Request.Skip)
            .Take(query.Request.SafePageSize)
            .Select(s => new
            {
                s.Id,
                s.SettlementNumber,
                Status = (byte)s.Status,
                s.PaymentMethodId,
                MethodName = s.PaymentMethod.Name,
                MethodNameAr = s.PaymentMethod.NameAr,
                s.PlatformReference,
                s.Amount,
                s.ExpectedSettlementDate,
                s.SettledDate,
                s.SalesInvoiceId,
                InvoiceNumber = s.SalesInvoice.InvoiceNumber,
                s.CustomerId,
                s.CreatedAt,
            })
            .ToListAsync(ct);

        var customerIds = rows.Where(r => r.CustomerId.HasValue).Select(r => r.CustomerId!.Value).Distinct().ToList();
        var customerRows = customerIds.Count == 0
            ? []
            : await uow.Repository<Customer>().QueryNoTracking()
                .Where(c => customerIds.Contains(c.Id))
                .Select(c => new { c.Id, c.DisplayName, c.DisplayNameAr })
                .ToListAsync(ct);
        var customers = customerRows.ToDictionary(
            c => c.Id,
            c => CustomerDisplayName.Choose(c.DisplayName, c.DisplayNameAr));

        var items = rows.Select(r => new BnplSettlementListItemDto(
            r.Id,
            r.SettlementNumber,
            r.Status,
            r.PaymentMethodId,
            r.MethodName,
            r.MethodNameAr,
            r.PlatformReference,
            r.Amount,
            r.ExpectedSettlementDate,
            r.SettledDate,
            r.SalesInvoiceId,
            r.InvoiceNumber,
            r.CustomerId.HasValue ? customers.GetValueOrDefault(r.CustomerId.Value) : null,
            r.CreatedAt)).ToList();

        return new PagedResult<BnplSettlementListItemDto>(
            items, query.Request.Page, query.Request.PageSize, total);
    }
}
