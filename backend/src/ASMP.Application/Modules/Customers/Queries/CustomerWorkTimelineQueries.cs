using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Common;
using ASMP.Application.Modules.Customers.Dtos;
using ASMP.Domain.Sales;
using ASMP.Domain.Vehicles;
using ASMP.Domain.Workshop;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Customers.Queries;

public sealed record ListCustomerWorkTimelineQuery(
    long CustomerId,
    PagedRequest Request,
    CustomerWorkEventCategory? Category = null) : IQuery<PagedResult<CustomerWorkTimelineItemDto>>;

internal sealed class ListCustomerWorkTimelineQueryHandler(IUnitOfWork uow)
    : IQueryHandler<ListCustomerWorkTimelineQuery, PagedResult<CustomerWorkTimelineItemDto>>
{
    public async Task<PagedResult<CustomerWorkTimelineItemDto>> HandleAsync(
        ListCustomerWorkTimelineQuery query,
        CancellationToken ct)
    {
        var events = await CustomerWorkTimelineBuilder.BuildAsync(uow, query.CustomerId, query.Category, ct);
        var request = query.Request;
        var total = events.Count;
        var page = events
            .Skip(request.Skip)
            .Take(request.SafePageSize)
            .ToList();

        return new PagedResult<CustomerWorkTimelineItemDto>(page, request.SafePage, request.SafePageSize, total);
    }
}

internal static class CustomerWorkTimelineBuilder
{
    private sealed record WorkEventRow(
        string EventKey,
        CustomerWorkEventType EventType,
        CustomerWorkEventCategory Category,
        string Title,
        string? Subtitle,
        string? ReferenceNumber,
        decimal? Amount,
        DateTime OccurredAt,
        long? EntityId,
        string? EntityType,
        string? VehiclePlate,
        long? VehicleId);

    public static async Task<int> CountAsync(IUnitOfWork uow, long customerId, CancellationToken ct)
    {
        var events = await BuildAsync(uow, customerId, category: null, ct);
        return events.Count;
    }

    public static async Task<List<CustomerWorkTimelineItemDto>> BuildAsync(
        IUnitOfWork uow,
        long customerId,
        CustomerWorkEventCategory? category,
        CancellationToken ct)
    {
        var rows = new List<WorkEventRow>();

        if (category is null or CustomerWorkEventCategory.Workshop)
            rows.AddRange(await LoadWorkshopEventsAsync(uow, customerId, ct));

        if (category is null or CustomerWorkEventCategory.Sales)
            rows.AddRange(await LoadSalesEventsAsync(uow, customerId, ct));

        if (category is null or CustomerWorkEventCategory.Payment)
            rows.AddRange(await LoadPaymentEventsAsync(uow, customerId, ct));

        if (category is null or CustomerWorkEventCategory.Settlement)
            rows.AddRange(await LoadSettlementEventsAsync(uow, customerId, ct));

        return rows
            .OrderByDescending(e => e.OccurredAt)
            .ThenByDescending(e => e.EntityId ?? 0)
            .Select(e => new CustomerWorkTimelineItemDto(
                e.EventKey,
                e.EventType,
                e.Category,
                e.Title,
                e.Subtitle,
                e.ReferenceNumber,
                e.Amount,
                e.OccurredAt,
                e.EntityId,
                e.EntityType,
                e.VehiclePlate,
                e.VehicleId))
            .ToList();
    }

    private static async Task<IReadOnlyList<WorkEventRow>> LoadWorkshopEventsAsync(
        IUnitOfWork uow,
        long customerId,
        CancellationToken ct)
    {
        var visits = await uow.Repository<Visit>().QueryNoTracking()
            .Where(v => v.CustomerId == customerId)
            .Select(v => new
            {
                v.Id,
                v.VisitNumber,
                v.CheckInAt,
                v.Status,
                v.VehicleId,
                Plate = v.Vehicle.PlateNumber,
            })
            .ToListAsync(ct);

        var visitEvents = visits.Select(v => new WorkEventRow(
            $"visit-{v.Id}",
            CustomerWorkEventType.Visit,
            CustomerWorkEventCategory.Workshop,
            "زيارة مركز الخدمة",
            VisitStatusLabel(v.Status),
            v.VisitNumber,
            null,
            v.CheckInAt,
            v.Id,
            "visit",
            v.Plate,
            v.VehicleId));

        var orders = await uow.Repository<ServiceOrder>().QueryNoTracking()
            .Where(o => o.Visit.CustomerId == customerId)
            .Select(o => new
            {
                o.Id,
                o.OrderNumber,
                o.Status,
                o.GrandTotal,
                o.CreatedAt,
                o.CompletedAt,
                o.Visit.VehicleId,
                Plate = o.Visit.Vehicle.PlateNumber,
            })
            .ToListAsync(ct);

        var orderEvents = orders.Select(o => new WorkEventRow(
            $"order-{o.Id}",
            CustomerWorkEventType.ServiceOrder,
            CustomerWorkEventCategory.Workshop,
            "أمر صيانة",
            ServiceOrderStatusLabel(o.Status),
            o.OrderNumber,
            o.GrandTotal > 0 ? o.GrandTotal : null,
            o.CompletedAt ?? o.CreatedAt,
            o.Id,
            "serviceOrder",
            o.Plate,
            o.VehicleId));

        return visitEvents.Concat(orderEvents).ToList();
    }

    private static async Task<IReadOnlyList<WorkEventRow>> LoadSalesEventsAsync(
        IUnitOfWork uow,
        long customerId,
        CancellationToken ct)
    {
        var invoices = await (
            from i in CustomerInvoiceQuery(uow, customerId)
            join v in uow.Repository<Vehicle>().QueryNoTracking() on i.VehicleId equals v.Id into vehicles
            from v in vehicles.DefaultIfEmpty()
            select new
            {
                i.Id,
                i.InvoiceNumber,
                i.InvoiceType,
                i.GrandTotal,
                i.PaymentStatus,
                i.CreatedAt,
                i.VehicleId,
                Plate = v != null ? v.PlateNumber : null,
            })
            .ToListAsync(ct);

        var invoiceEvents = invoices.Select(i => new WorkEventRow(
            $"invoice-{i.Id}",
            CustomerWorkEventType.SalesInvoice,
            CustomerWorkEventCategory.Sales,
            InvoiceTypeLabel(i.InvoiceType),
            InvoicePaymentStatusLabel(i.PaymentStatus),
            i.InvoiceNumber,
            i.GrandTotal,
            i.CreatedAt,
            i.Id,
            "invoice",
            i.Plate,
            i.VehicleId));

        var returns = await uow.Repository<SalesReturn>().QueryNoTracking()
            .Where(r => r.OriginalInvoice.CustomerId == customerId && r.Status == ReturnStatus.Posted)
            .Select(r => new
            {
                r.Id,
                r.ReturnNumber,
                r.GrandTotal,
                r.ReturnDate,
                r.Reason,
                r.CreatedAt,
            })
            .ToListAsync(ct);

        var returnEvents = returns.Select(r => new WorkEventRow(
            $"return-{r.Id}",
            CustomerWorkEventType.SalesReturn,
            CustomerWorkEventCategory.Sales,
            "مرتجع مبيعات",
            r.Reason,
            r.ReturnNumber,
            r.GrandTotal,
            r.CreatedAt,
            r.Id,
            "return",
            null,
            null));

        return invoiceEvents.Concat(returnEvents).ToList();
    }

    private static async Task<IReadOnlyList<WorkEventRow>> LoadPaymentEventsAsync(
        IUnitOfWork uow,
        long customerId,
        CancellationToken ct)
    {
        var payments = await uow.Repository<Payment>().QueryNoTracking()
            .Where(p =>
                p.CustomerId == customerId &&
                p.PaymentType == PaymentType.CustomerReceipt &&
                p.Status == PaymentRecordStatus.Completed)
            .Select(p => new
            {
                p.Id,
                p.PaymentNumber,
                p.Amount,
                p.CreatedAt,
                MethodName = p.PaymentMethod.NameAr ?? p.PaymentMethod.Name,
            })
            .ToListAsync(ct);

        return payments.Select(p => new WorkEventRow(
            $"payment-{p.Id}",
            CustomerWorkEventType.Payment,
            CustomerWorkEventCategory.Payment,
            "تحصيل",
            p.MethodName,
            p.PaymentNumber,
            p.Amount,
            p.CreatedAt,
            p.Id,
            "payment",
            null,
            null)).ToList();
    }

    private static async Task<IReadOnlyList<WorkEventRow>> LoadSettlementEventsAsync(
        IUnitOfWork uow,
        long customerId,
        CancellationToken ct)
    {
        var settlements = await uow.Repository<BnplSettlement>().QueryNoTracking()
            .Where(s => s.CustomerId == customerId && s.Status != BnplSettlementStatus.Void)
            .Select(s => new
            {
                s.Id,
                s.SettlementNumber,
                s.Amount,
                s.Status,
                s.PlatformReference,
                s.CreatedAt,
                s.SettledAt,
                MethodName = s.PaymentMethod.NameAr ?? s.PaymentMethod.Name,
                InvoiceNumber = s.SalesInvoice.InvoiceNumber,
            })
            .ToListAsync(ct);

        return settlements.Select(s =>
        {
            var settled = s.Status == BnplSettlementStatus.Settled && s.SettledAt.HasValue;
            return new WorkEventRow(
                $"bnpl-{s.Id}",
                CustomerWorkEventType.BnplSettlement,
                CustomerWorkEventCategory.Settlement,
                settled ? "تسوية BNPL" : "BNPL — في انتظار التسوية",
                settled
                    ? $"{s.MethodName} · فاتورة {s.InvoiceNumber}"
                    : $"{s.MethodName} · مرجع {s.PlatformReference}",
                s.SettlementNumber,
                s.Amount,
                settled ? s.SettledAt!.Value : s.CreatedAt,
                s.Id,
                "bnplSettlement",
                null,
                null);
        }).ToList();
    }

    private static IQueryable<SalesInvoice> CustomerInvoiceQuery(IUnitOfWork uow, long customerId) =>
        uow.Repository<SalesInvoice>().QueryNoTracking()
            .Where(i => i.CustomerId == customerId)
            .Where(i => !(i.Status == InvoiceStatus.Draft && i.InvoiceType == InvoiceType.Pos))
            .Where(i => i.Status != InvoiceStatus.Void);

    private static string VisitStatusLabel(VisitStatus status) => status switch
    {
        VisitStatus.CheckedIn => "تسجيل دخول",
        VisitStatus.InProgress => "قيد التنفيذ",
        VisitStatus.AwaitingApproval => "بانتظار الموافقة",
        VisitStatus.Completed => "مكتملة",
        VisitStatus.Cancelled => "ملغاة",
        _ => status.ToString(),
    };

    private static string ServiceOrderStatusLabel(ServiceOrderStatus status) => status switch
    {
        ServiceOrderStatus.Draft => "مسودة",
        ServiceOrderStatus.Scheduled => "مجدول",
        ServiceOrderStatus.InProgress => "قيد التنفيذ",
        ServiceOrderStatus.AwaitingParts => "بانتظار قطع",
        ServiceOrderStatus.AwaitingApproval => "بانتظار الموافقة",
        ServiceOrderStatus.QualityCheck => "فحص جودة",
        ServiceOrderStatus.Completed => "مكتمل",
        ServiceOrderStatus.Invoiced => "مُفوتر",
        ServiceOrderStatus.Cancelled => "ملغى",
        _ => status.ToString(),
    };

    private static string InvoiceTypeLabel(InvoiceType type) => type switch
    {
        InvoiceType.Pos => "فاتورة نقطة بيع",
        InvoiceType.ServiceOrder => "فاتورة صيانة",
        _ => "فاتورة مبيعات",
    };

    private static string InvoicePaymentStatusLabel(InvoicePaymentStatus status) => status switch
    {
        InvoicePaymentStatus.Unpaid => "غير مدفوعة",
        InvoicePaymentStatus.Partial => "مدفوعة جزئياً",
        InvoicePaymentStatus.Paid => "مدفوعة",
        _ => status.ToString(),
    };
}
