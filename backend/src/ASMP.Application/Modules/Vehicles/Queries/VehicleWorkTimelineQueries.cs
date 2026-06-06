using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Common;
using ASMP.Application.Modules.Vehicles.Dtos;
using ASMP.Application.Modules.Vehicles.Services;
using ASMP.Domain.Sales;
using ASMP.Domain.Vehicles;
using ASMP.Domain.Workshop;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Vehicles.Queries;

public sealed record ListVehicleWorkTimelineQuery(
    long VehicleId,
    PagedRequest Request,
    byte? Filter = null) : IQuery<PagedResult<VehicleWorkTimelineItemDto>>;

internal sealed class ListVehicleWorkTimelineQueryHandler(IUnitOfWork uow)
    : IQueryHandler<ListVehicleWorkTimelineQuery, PagedResult<VehicleWorkTimelineItemDto>>
{
    public async Task<PagedResult<VehicleWorkTimelineItemDto>> HandleAsync(
        ListVehicleWorkTimelineQuery query,
        CancellationToken ct)
    {
        var events = await VehicleWorkTimelineBuilder.BuildAsync(uow, query.VehicleId, query.Filter, ct);
        var request = query.Request;
        var page = events.Skip(request.Skip).Take(request.SafePageSize).ToList();
        return new PagedResult<VehicleWorkTimelineItemDto>(page, request.SafePage, request.SafePageSize, events.Count);
    }
}

internal static class VehicleWorkTimelineBuilder
{
    private sealed record WorkEventRow(
        string EventKey,
        VehicleWorkEventType EventType,
        string Title,
        string? Subtitle,
        string? ReferenceNumber,
        decimal? Amount,
        int? Mileage,
        DateTime OccurredAt,
        long? EntityId,
        string? EntityType,
        byte? Status,
        IReadOnlyList<VehicleWorkLineCategory> LineCategories,
        IReadOnlyList<VehicleWorkLineGroupDto> LineGroups,
        long? LinkedInvoiceId,
        string? LinkedInvoiceNumber);

    public static async Task<int> CountAsync(IUnitOfWork uow, long vehicleId, CancellationToken ct)
    {
        var events = await BuildAsync(uow, vehicleId, filter: null, ct);
        return events.Count;
    }

    public static async Task<List<VehicleWorkTimelineItemDto>> BuildAsync(
        IUnitOfWork uow,
        long vehicleId,
        byte? filter,
        CancellationToken ct)
    {
        var rows = new List<WorkEventRow>();
        rows.AddRange(await LoadVisitEventsAsync(uow, vehicleId, ct));
        rows.AddRange(await LoadServiceOrderEventsAsync(uow, vehicleId, ct));
        rows.AddRange(await LoadOilChangeEventsAsync(uow, vehicleId, ct));
        rows.AddRange(await LoadSaleInvoiceEventsAsync(uow, vehicleId, ct));

        var filtered = filter is null
            ? rows
            : rows.Where(e => MatchesFilter(e, filter.Value)).ToList();

        return filtered
            .OrderByDescending(e => e.OccurredAt)
            .ThenByDescending(e => e.EntityId ?? 0)
            .Select(e => new VehicleWorkTimelineItemDto(
                e.EventKey,
                e.EventType,
                e.Title,
                e.Subtitle,
                e.ReferenceNumber,
                e.Amount,
                e.Mileage,
                e.OccurredAt,
                e.EntityId,
                e.EntityType,
                e.Status,
                e.LineCategories,
                e.LineGroups,
                e.LinkedInvoiceId,
                e.LinkedInvoiceNumber))
            .ToList();
    }

    private static bool MatchesFilter(WorkEventRow row, byte filter)
    {
        if (filter == (byte)VehicleWorkTimelineFilter.Visit)
            return row.EventType == VehicleWorkEventType.Visit;
        if (filter == (byte)VehicleWorkTimelineFilter.ServiceOrder)
            return row.EventType == VehicleWorkEventType.ServiceOrder;
        if (filter == (byte)VehicleWorkTimelineFilter.OilChange)
            return row.EventType == VehicleWorkEventType.OilChange;
        if (filter == (byte)VehicleWorkTimelineFilter.Sale)
            return row.EventType == VehicleWorkEventType.Sale;

        if (Enum.IsDefined(typeof(VehicleWorkLineCategory), filter))
        {
            var category = (VehicleWorkLineCategory)filter;
            return row.LineCategories.Contains(category);
        }

        return true;
    }

    private static async Task<IReadOnlyList<WorkEventRow>> LoadVisitEventsAsync(
        IUnitOfWork uow,
        long vehicleId,
        CancellationToken ct)
    {
        var visits = await uow.Repository<Visit>().QueryNoTracking()
            .Where(v => v.VehicleId == vehicleId && v.Status != VisitStatus.Cancelled)
            .Select(v => new
            {
                v.Id,
                v.VisitNumber,
                v.CheckInAt,
                v.MileageIn,
                v.Status,
                OrderCount = v.ServiceOrders.Count,
            })
            .ToListAsync(ct);

        return visits.Select(v =>
        {
            var statusLabel = VisitStatusLabel(v.Status);
            var subtitle = v.OrderCount > 0
                ? $"{statusLabel} · {v.OrderCount} أمر صيانة"
                : statusLabel;

            return new WorkEventRow(
                $"visit-{v.Id}",
                VehicleWorkEventType.Visit,
                "زيارة مركز الخدمة",
                subtitle,
                v.VisitNumber,
                null,
                v.MileageIn,
                v.CheckInAt,
                v.Id,
                "visit",
                (byte)v.Status,
                [],
                [],
                null,
                null);
        }).ToList();
    }

    private static async Task<IReadOnlyList<WorkEventRow>> LoadServiceOrderEventsAsync(
        IUnitOfWork uow,
        long vehicleId,
        CancellationToken ct)
    {
        var orders = await uow.Repository<ServiceOrder>().QueryNoTracking()
            .Where(o => o.Visit.VehicleId == vehicleId)
            .Select(o => new
            {
                o.Id,
                o.OrderNumber,
                o.Status,
                o.GrandTotal,
                o.CreatedAt,
                o.CompletedAt,
                o.SalesInvoiceId,
                VisitNumber = o.Visit.VisitNumber,
                MileageIn = o.Visit.MileageIn,
                Lines = o.Lines.Select(l => new
                {
                    l.LineType,
                    l.ServiceCode,
                    l.Description,
                    l.Quantity,
                    l.LineTotal,
                    ProductName = l.Product != null ? (l.Product.NameAr ?? l.Product.Name) : null,
                    CategoryCode = l.Product != null && l.Product.Category != null ? l.Product.Category.Code : null,
                }).ToList(),
            })
            .ToListAsync(ct);

        var invoiceIds = orders.Where(o => o.SalesInvoiceId.HasValue).Select(o => o.SalesInvoiceId!.Value).Distinct().ToList();
        var invoiceNumbers = invoiceIds.Count == 0
            ? new Dictionary<long, string>()
            : await uow.Repository<SalesInvoice>().QueryNoTracking()
                .Where(i => invoiceIds.Contains(i.Id))
                .ToDictionaryAsync(i => i.Id, i => i.InvoiceNumber, ct);

        return orders.Select(o =>
        {
            var invoiceNumber = o.SalesInvoiceId.HasValue && invoiceNumbers.TryGetValue(o.SalesInvoiceId.Value, out var num)
                ? num
                : null;
            var classified = o.Lines.Select(l =>
            {
                var category = VehicleWorkLineClassifier.Classify(
                    l.LineType,
                    l.ServiceCode,
                    l.CategoryCode,
                    l.Description,
                    l.ProductName);
                var label = string.IsNullOrWhiteSpace(l.ProductName) ? l.Description : l.ProductName!;
                if (l.Quantity > 1)
                    label = $"{label} × {l.Quantity:G0}";
                return (category, label, l.LineTotal);
            }).ToList();

            var categories = classified.Select(x => x.category).Distinct().OrderBy(c => c).ToList();
            var groups = classified
                .GroupBy(x => x.category)
                .OrderBy(g => g.Key)
                .Select(g => new VehicleWorkLineGroupDto(
                    g.Key,
                    VehicleWorkLineClassifier.Label(g.Key),
                    g.Select(x => x.label).Distinct().ToList(),
                    g.Sum(x => x.LineTotal)))
                .ToList();

            var categorySummary = groups.Count > 0
                ? string.Join(" · ", groups.Select(g => $"{g.CategoryLabel}: {string.Join("، ", g.Items.Take(3))}"))
                : null;

            var subtitle = ServiceOrderStatusLabel(o.Status);
            if (o.SalesInvoiceId.HasValue && !string.IsNullOrWhiteSpace(invoiceNumber))
                subtitle = $"{subtitle} · مُفوتر — {invoiceNumber}";
            if (!string.IsNullOrWhiteSpace(categorySummary))
                subtitle = $"{subtitle} — {categorySummary}";

            return new WorkEventRow(
                $"order-{o.Id}",
                VehicleWorkEventType.ServiceOrder,
                "أمر صيانة",
                subtitle,
                o.OrderNumber,
                o.GrandTotal > 0 ? o.GrandTotal : null,
                o.MileageIn,
                o.CompletedAt ?? o.CreatedAt,
                o.Id,
                "serviceOrder",
                (byte)o.Status,
                categories,
                groups,
                o.SalesInvoiceId,
                invoiceNumber);
        }).ToList();
    }

    private static async Task<IReadOnlyList<WorkEventRow>> LoadOilChangeEventsAsync(
        IUnitOfWork uow,
        long vehicleId,
        CancellationToken ct)
    {
        var logs = await uow.Repository<MileageLog>().QueryNoTracking()
            .Where(m => m.VehicleId == vehicleId && m.SourceType == MileageSourceType.OilChange)
            .Select(m => new { m.Id, m.Mileage, m.RecordedAt })
            .ToListAsync(ct);

        return logs.Select(m => new WorkEventRow(
            $"oil-{m.Id}",
            VehicleWorkEventType.OilChange,
            "تغيير زيت",
            $"قراءة العداد: {m.Mileage:N0} كم",
            null,
            null,
            m.Mileage,
            m.RecordedAt,
            m.Id,
            "oilChange",
            null,
            [VehicleWorkLineCategory.Oil],
            [
                new VehicleWorkLineGroupDto(
                    VehicleWorkLineCategory.Oil,
                    VehicleWorkLineClassifier.Label(VehicleWorkLineCategory.Oil),
                    ["تغيير زيت مسجّل"],
                    0),
            ],
            null,
            null)).ToList();
    }

    private static async Task<IReadOnlyList<WorkEventRow>> LoadSaleInvoiceEventsAsync(
        IUnitOfWork uow,
        long vehicleId,
        CancellationToken ct)
    {
        var linkedOrderInvoiceIds = await uow.Repository<ServiceOrder>().QueryNoTracking()
            .Where(o => o.Visit.VehicleId == vehicleId && o.SalesInvoiceId != null)
            .Select(o => o.SalesInvoiceId!.Value)
            .ToListAsync(ct);

        var linkedSet = linkedOrderInvoiceIds.ToHashSet();

        var invoiceHeaders = await VehicleInvoices(uow, vehicleId)
            .Where(i => i.ServiceOrderId == null || !linkedSet.Contains(i.Id))
            .Select(i => new { i.Id, i.InvoiceNumber, i.InvoiceType, i.GrandTotal, i.CreatedAt })
            .ToListAsync(ct);

        if (invoiceHeaders.Count == 0)
            return [];

        var invoiceIds = invoiceHeaders.Select(i => i.Id).ToList();
        var rawLines = await uow.Repository<SalesInvoiceLine>().QueryNoTracking()
            .Where(line => invoiceIds.Contains(line.InvoiceId))
            .Select(line => new
            {
                line.InvoiceId,
                line.ProductId,
                line.Description,
                line.Quantity,
                line.LineTotal,
            })
            .ToListAsync(ct);

        var productIds = rawLines.Where(l => l.ProductId.HasValue).Select(l => l.ProductId!.Value).Distinct().ToList();
        var productLookup = productIds.Count == 0
            ? new Dictionary<long, (string Name, string? CategoryCode)>()
            : await uow.Repository<ASMP.Domain.Products.Product>().QueryNoTracking()
                .Where(p => productIds.Contains(p.Id))
                .Select(p => new
                {
                    p.Id,
                    Name = p.NameAr ?? p.Name,
                    CategoryCode = p.Category != null ? p.Category.Code : null,
                })
                .ToDictionaryAsync(p => p.Id, p => (p.Name, p.CategoryCode), ct);

        var lineRows = rawLines.Select(line =>
        {
            string? productName = null;
            string? categoryCode = null;
            if (line.ProductId.HasValue && productLookup.TryGetValue(line.ProductId.Value, out var product))
            {
                productName = product.Name;
                categoryCode = product.CategoryCode;
            }

            return new
            {
                line.InvoiceId,
                line.ProductId,
                line.Description,
                line.Quantity,
                line.LineTotal,
                ProductName = productName,
                CategoryCode = categoryCode,
            };
        }).ToList();

        var linesByInvoice = lineRows.GroupBy(l => l.InvoiceId).ToDictionary(g => g.Key, g => g.ToList());

        return invoiceHeaders.Select(i =>
        {
            var lines = linesByInvoice.GetValueOrDefault(i.Id) ?? [];
            var classified = lines.Select(l =>
            {
                var category = VehicleWorkLineClassifier.ClassifyInvoiceLine(
                    l.ProductId, l.CategoryCode, l.Description, l.ProductName);
                var label = string.IsNullOrWhiteSpace(l.ProductName) ? l.Description : l.ProductName!;
                if (l.Quantity > 1)
                    label = $"{label} × {l.Quantity:G0}";
                return (category, label, l.LineTotal);
            }).ToList();

            var categories = classified.Select(x => x.category).Distinct().OrderBy(c => c).ToList();
            var groups = classified
                .GroupBy(x => x.category)
                .OrderBy(g => g.Key)
                .Select(g => new VehicleWorkLineGroupDto(
                    g.Key,
                    VehicleWorkLineClassifier.Label(g.Key),
                    g.Select(x => x.label).Distinct().ToList(),
                    g.Sum(x => x.LineTotal)))
                .ToList();

            var categorySummary = groups.Count > 0
                ? string.Join(" · ", groups.Select(g => $"{g.CategoryLabel}: {string.Join("، ", g.Items.Take(3))}"))
                : null;

            var title = i.InvoiceType == InvoiceType.Pos ? "بيع — نقطة بيع" : "بيع — فاتورة";
            var subtitle = categorySummary;

            return new WorkEventRow(
                $"sale-{i.Id}",
                VehicleWorkEventType.Sale,
                title,
                subtitle,
                i.InvoiceNumber,
                i.GrandTotal,
                null,
                i.CreatedAt,
                i.Id,
                "invoice",
                null,
                categories,
                groups,
                i.Id,
                i.InvoiceNumber);
        }).ToList();
    }

    public static Task<int> CountInvoicesAsync(IUnitOfWork uow, long vehicleId, CancellationToken ct) =>
        VehicleInvoices(uow, vehicleId).CountAsync(ct);

    private static IQueryable<SalesInvoice> VehicleInvoices(IUnitOfWork uow, long vehicleId) =>
        uow.Repository<SalesInvoice>().QueryNoTracking()
            .Where(i => i.VehicleId == vehicleId)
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
}
