using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Workshop.Dtos;
using ASMP.Domain.Common;
using ASMP.Domain.Workshop;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Workshop.Queries;

public sealed record GetWorkshopDashboardQuery(long? BranchId) : IQuery<Result<WorkshopDashboardDto>>;

internal sealed class GetWorkshopDashboardQueryHandler(
    IWorkshopDataAccess data, IBranchScopeService branchScope, ICurrentUser user)
    : IQueryHandler<GetWorkshopDashboardQuery, Result<WorkshopDashboardDto>>
{
    public async Task<Result<WorkshopDashboardDto>> HandleAsync(GetWorkshopDashboardQuery query, CancellationToken ct)
    {
        var branchesResult = await BranchScopeHelper.RequireAsync(branchScope, query.BranchId, ct);
        if (branchesResult.IsFailure) return branchesResult.Error;
        var branches = branchesResult.Value!;
        return await data.GetDashboardAsync(branches, ct);
    }
}

public sealed record ListVisitsQuery(PagedRequest Request, long? BranchId, byte? Status, bool? ActiveOnly)
    : IQuery<PagedResult<VisitListItemDto>>;

internal sealed class ListVisitsQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<ListVisitsQuery, PagedResult<VisitListItemDto>>
{
    public async Task<PagedResult<VisitListItemDto>> HandleAsync(ListVisitsQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return new PagedResult<VisitListItemDto>([], 1, 20, 0);

        var req = query.Request;
        var q = uow.Repository<Visit>().QueryNoTracking()
            .Where(v => v.BranchId == branch.Value);

        if (query.Status.HasValue)
            q = q.Where(v => v.Status == (VisitStatus)query.Status.Value);
        if (query.ActiveOnly == true)
            q = q.Where(v => v.Status == VisitStatus.CheckedIn || v.Status == VisitStatus.InProgress || v.Status == VisitStatus.AwaitingApproval);

        if (!string.IsNullOrWhiteSpace(req.Search))
        {
            var s = req.Search.Trim();
            q = q.Where(v =>
                EF.Functions.Like(v.VisitNumber, $"%{s}%") ||
                EF.Functions.Like(v.Customer.DisplayName, $"%{s}%") ||
                EF.Functions.Like(v.Vehicle.PlateNumber, $"%{s}%"));
        }

        var total = await q.LongCountAsync(ct);
        var items = await q.OrderByDescending(v => v.CheckInAt)
            .Skip(req.Skip).Take(req.SafePageSize)
            .Select(v => new VisitListItemDto(
                v.Id, v.PublicId, v.VisitNumber, v.CustomerId, v.Customer.DisplayName,
                v.VehicleId, v.Vehicle.PlateNumber, (byte)v.Status, v.CheckInAt, v.MileageIn,
                v.ServiceOrders.Count))
            .ToListAsync(ct);

        return new PagedResult<VisitListItemDto>(items, req.SafePage, req.SafePageSize, total);
    }
}

public sealed record GetVisitQuery(long Id) : IQuery<Result<VisitDetailDto>>;

internal sealed class GetVisitQueryHandler(IUnitOfWork uow, IWorkshopDataAccess data, ICurrentUser user)
    : IQueryHandler<GetVisitQuery, Result<VisitDetailDto>>
{
    public async Task<Result<VisitDetailDto>> HandleAsync(GetVisitQuery query, CancellationToken ct)
    {
        var row = await uow.Repository<Visit>().QueryNoTracking()
            .Where(v => v.Id == query.Id)
            .Select(v => new
            {
                v.Id, v.PublicId, v.VisitNumber, v.BranchId, v.CustomerId, CustomerName = v.Customer.DisplayName,
                v.VehicleId, VehiclePlate = v.Vehicle.PlateNumber,
                MakeModel = string.IsNullOrEmpty(v.Vehicle.MakeName) ? v.Vehicle.ModelName
                    : (v.Vehicle.MakeName + (v.Vehicle.ModelName != null ? " " + v.Vehicle.ModelName : "")),
                v.Status, v.CheckInAt, v.CheckOutAt, v.MileageIn, v.FuelLevel, v.CustomerComplaint, v.AssignedAdvisorId,
                Orders = v.ServiceOrders.Select(o => new
                {
                    o.Id, o.PublicId, o.OrderNumber, o.Status, o.Priority, o.GrandTotal, o.AssignedTechnicianId,
                }).ToList(),
            })
            .FirstOrDefaultAsync(ct);

        if (row is null) return Error.NotFound("Visit.NotFound", "الزيارة غير موجودة");
        if (!user.IsGlobalAdmin && user.BranchId != row.BranchId)
            return Error.Forbidden("Visit.Forbidden", "لا يمكنك عرض هذه الزيارة");

        var techIds = row.Orders.Where(o => o.AssignedTechnicianId.HasValue).Select(o => o.AssignedTechnicianId!.Value).Distinct().ToList();
        var techNames = await data.GetUserDisplayNamesAsync(techIds, ct);

        var orders = row.Orders.Select(o => new ServiceOrderSummaryDto(
            o.Id, o.PublicId, o.OrderNumber, (byte)o.Status, (byte)o.Priority, o.GrandTotal,
            o.AssignedTechnicianId.HasValue && techNames.TryGetValue(o.AssignedTechnicianId.Value, out var n) ? n : null)).ToList();

        return new VisitDetailDto(
            row.Id, row.PublicId, row.VisitNumber, row.BranchId, row.CustomerId, row.CustomerName,
            row.VehicleId, row.VehiclePlate, row.MakeModel, (byte)row.Status,
            row.CheckInAt, row.CheckOutAt, row.MileageIn, row.FuelLevel, row.CustomerComplaint,
            row.AssignedAdvisorId, orders);
    }
}

public sealed record ListServiceOrdersQuery(
    PagedRequest Request, long? BranchId, long? VisitId, byte? Status, long? TechnicianId)
    : IQuery<PagedResult<ServiceOrderListItemDto>>;

internal sealed class ListServiceOrdersQueryHandler(IUnitOfWork uow, IWorkshopDataAccess data, ICurrentUser user)
    : IQueryHandler<ListServiceOrdersQuery, PagedResult<ServiceOrderListItemDto>>
{
    public async Task<PagedResult<ServiceOrderListItemDto>> HandleAsync(ListServiceOrdersQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return new PagedResult<ServiceOrderListItemDto>([], 1, 20, 0);

        var req = query.Request;
        var q = uow.Repository<ServiceOrder>().QueryNoTracking()
            .Where(o => o.BranchId == branch.Value);

        if (query.VisitId.HasValue) q = q.Where(o => o.VisitId == query.VisitId);
        if (query.Status.HasValue) q = q.Where(o => o.Status == (ServiceOrderStatus)query.Status.Value);
        if (query.TechnicianId.HasValue) q = q.Where(o => o.AssignedTechnicianId == query.TechnicianId);

        if (!string.IsNullOrWhiteSpace(req.Search))
        {
            var s = req.Search.Trim();
            q = q.Where(o =>
                EF.Functions.Like(o.OrderNumber, $"%{s}%") ||
                EF.Functions.Like(o.Visit.VisitNumber, $"%{s}%") ||
                EF.Functions.Like(o.Visit.Customer.DisplayName, $"%{s}%") ||
                EF.Functions.Like(o.Visit.Vehicle.PlateNumber, $"%{s}%"));
        }

        var total = await q.LongCountAsync(ct);
        var rows = await q.OrderByDescending(o => o.CreatedAt)
            .Skip(req.Skip).Take(req.SafePageSize)
            .Select(o => new
            {
                o.Id, o.PublicId, o.OrderNumber, VisitNumber = o.Visit.VisitNumber,
                o.Status, o.Priority, CustomerName = o.Visit.Customer.DisplayName, VehiclePlate = o.Visit.Vehicle.PlateNumber,
                o.AssignedTechnicianId, BayName = o.Bay != null ? o.Bay.Name : null, o.GrandTotal, o.PromisedAt, o.CreatedAt,
            })
            .ToListAsync(ct);

        var techIds = rows.Where(r => r.AssignedTechnicianId.HasValue).Select(r => r.AssignedTechnicianId!.Value).Distinct().ToList();
        var techNames = await data.GetUserDisplayNamesAsync(techIds, ct);

        var items = rows.Select(o => new ServiceOrderListItemDto(
            o.Id, o.PublicId, o.OrderNumber, o.VisitNumber, (byte)o.Status, (byte)o.Priority,
            o.CustomerName, o.VehiclePlate,
            o.AssignedTechnicianId.HasValue && techNames.TryGetValue(o.AssignedTechnicianId.Value, out var n) ? n : null,
            o.BayName, o.GrandTotal, o.PromisedAt, o.CreatedAt)).ToList();

        return new PagedResult<ServiceOrderListItemDto>(items, req.SafePage, req.SafePageSize, total);
    }
}

public sealed record GetServiceOrderQuery(long Id) : IQuery<Result<ServiceOrderDetailDto>>;

internal sealed class GetServiceOrderQueryHandler(IUnitOfWork uow, IWorkshopDataAccess data, ICurrentUser user)
    : IQueryHandler<GetServiceOrderQuery, Result<ServiceOrderDetailDto>>
{
    public async Task<Result<ServiceOrderDetailDto>> HandleAsync(GetServiceOrderQuery query, CancellationToken ct)
    {
        var order = await uow.Repository<ServiceOrder>().QueryNoTracking()
            .Where(o => o.Id == query.Id)
            .Select(o => new
            {
                o.Id, o.PublicId, o.OrderNumber, o.BranchId, o.VisitId, o.Visit.VisitNumber,
                o.Visit.CustomerId, CustomerName = o.Visit.Customer.DisplayName,
                o.Visit.VehicleId, VehiclePlate = o.Visit.Vehicle.PlateNumber,
                o.Status, o.Priority, o.BayId, BayName = o.Bay != null ? o.Bay.Name : null,
                o.AssignedTechnicianId, o.PromisedAt, o.StartedAt, o.CompletedAt,
                o.LaborTotal, o.PartsTotal, o.DiscountAmount, o.TaxAmount, o.GrandTotal,
                o.SalesInvoiceId, o.Notes,
                Lines = o.Lines.OrderBy(l => l.SortOrder).Select(l => new ServiceOrderLineDto(
                    l.Id, (byte)l.LineType, l.ProductId, l.Product != null ? l.Product.Name : null,
                    l.ServiceCode, l.Description, l.Quantity, l.UnitPrice, l.DiscountAmount, l.TaxRate,
                    l.TaxAmount, l.LineTotal, l.TechnicianId, (byte)l.Status, l.SortOrder, l.InventoryLedgerId)).ToList(),
                History = o.StatusHistory.OrderByDescending(h => h.ChangedAt).Select(h => new StatusHistoryDto(
                    h.Id, h.FromStatus != null ? (byte?)h.FromStatus : null, (byte)h.ToStatus, h.ChangedAt, h.Notes)).ToList(),
                LaborRaw = o.LaborEntries.OrderByDescending(t => t.StartedAt).Select(t => new
                {
                    t.Id, t.TechnicianId, t.StartedAt, t.EndedAt, t.HourlyRate,
                }).ToList(),
            })
            .FirstOrDefaultAsync(ct);

        if (order is null) return Error.NotFound("ServiceOrder.NotFound", "أمر الخدمة غير موجود");

        if (!user.IsGlobalAdmin && user.BranchId != order.BranchId)
            return Error.Forbidden("ServiceOrder.Forbidden", "لا يمكنك عرض هذا الأمر");

        var userIds = order.LaborRaw.Select(l => l.TechnicianId).ToList();
        if (order.AssignedTechnicianId.HasValue) userIds.Add(order.AssignedTechnicianId.Value);
        var names = await data.GetUserDisplayNamesAsync(userIds.Distinct(), ct);

        string? techName = order.AssignedTechnicianId.HasValue && names.TryGetValue(order.AssignedTechnicianId.Value, out var tn) ? tn : null;

        var labor = order.LaborRaw.Select(t =>
        {
            decimal? hours = t.EndedAt.HasValue ? (decimal)(t.EndedAt.Value - t.StartedAt).TotalHours : null;
            decimal? cost = hours.HasValue && t.HourlyRate.HasValue ? hours * t.HourlyRate : null;
            names.TryGetValue(t.TechnicianId, out var name);
            return new LaborEntryDto(t.Id, t.TechnicianId, name ?? "", t.StartedAt, t.EndedAt, t.HourlyRate, hours, cost);
        }).ToList();

        return new ServiceOrderDetailDto(
            order.Id, order.PublicId, order.OrderNumber, order.BranchId, order.VisitId, order.VisitNumber,
            order.CustomerId, order.CustomerName, order.VehicleId, order.VehiclePlate,
            (byte)order.Status, (byte)order.Priority, order.BayId, order.BayName,
            order.AssignedTechnicianId, techName, order.PromisedAt, order.StartedAt, order.CompletedAt,
            order.LaborTotal, order.PartsTotal, order.DiscountAmount, order.TaxAmount, order.GrandTotal,
            order.SalesInvoiceId, order.Notes, order.Lines, order.History, labor);
    }
}

public sealed record GetVehicleServiceHistoryQuery(long VehicleId) : IQuery<Result<VehicleServiceHistoryDto>>;

internal sealed class GetVehicleServiceHistoryQueryHandler(IWorkshopDataAccess data)
    : IQueryHandler<GetVehicleServiceHistoryQuery, Result<VehicleServiceHistoryDto>>
{
    public async Task<Result<VehicleServiceHistoryDto>> HandleAsync(GetVehicleServiceHistoryQuery query, CancellationToken ct) =>
        await data.GetVehicleHistoryAsync(query.VehicleId, ct);
}

public sealed record ListWorkshopBaysQuery(long? BranchId) : IQuery<IReadOnlyList<WorkshopBayDto>>;

internal sealed class ListWorkshopBaysQueryHandler(IWorkshopDataAccess data, ICurrentUser user)
    : IQueryHandler<ListWorkshopBaysQuery, IReadOnlyList<WorkshopBayDto>>
{
    public async Task<IReadOnlyList<WorkshopBayDto>> HandleAsync(ListWorkshopBaysQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return [];
        return await data.ListBaysAsync(branch.Value, ct);
    }
}

public sealed record ListWorkshopServicesQuery(bool? ActiveOnly) : IQuery<IReadOnlyList<WorkshopServiceDto>>;

internal sealed class ListWorkshopServicesQueryHandler(IWorkshopDataAccess data)
    : IQueryHandler<ListWorkshopServicesQuery, IReadOnlyList<WorkshopServiceDto>>
{
    public Task<IReadOnlyList<WorkshopServiceDto>> HandleAsync(ListWorkshopServicesQuery query, CancellationToken ct) =>
        data.ListServicesAsync(query.ActiveOnly, ct);
}

public sealed record GetInspectionTemplateQuery(int? TemplateId) : IQuery<Result<InspectionTemplateDto>>;

internal sealed class GetInspectionTemplateQueryHandler(IWorkshopDataAccess data)
    : IQueryHandler<GetInspectionTemplateQuery, Result<InspectionTemplateDto>>
{
    public async Task<Result<InspectionTemplateDto>> HandleAsync(GetInspectionTemplateQuery query, CancellationToken ct)
    {
        var template = await data.GetInspectionTemplateAsync(query.TemplateId, ct);
        return template is null
            ? Error.NotFound("InspectionTemplate.NotFound", "قالب الفحص غير موجود")
            : template;
    }
}

public sealed record GetVisitInspectionQuery(long VisitId) : IQuery<Result<InspectionDto>>;

internal sealed class GetVisitInspectionQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetVisitInspectionQuery, Result<InspectionDto>>
{
    public async Task<Result<InspectionDto>> HandleAsync(GetVisitInspectionQuery query, CancellationToken ct)
    {
        var inspection = await uow.Repository<Inspection>().QueryNoTracking()
            .Where(i => i.VisitId == query.VisitId)
            .OrderByDescending(i => i.InspectedAt)
            .Select(i => new InspectionDto(
                i.Id, i.VisitId, i.TemplateId, i.InspectedAt, i.OverallNotes,
                i.Results.Select(r => new InspectionResultDto(r.TemplateItemId, (byte)r.ResultStatus, r.Notes)).ToList()))
            .FirstOrDefaultAsync(ct);

        return inspection is null
            ? Error.NotFound("Inspection.NotFound", "لا يوجد فحص لهذه الزيارة")
            : inspection;
    }
}

public sealed record ListTechniciansQuery() : IQuery<IReadOnlyList<TechnicianLookupDto>>;

internal sealed class ListTechniciansQueryHandler(IWorkshopDataAccess data)
    : IQueryHandler<ListTechniciansQuery, IReadOnlyList<TechnicianLookupDto>>
{
    public Task<IReadOnlyList<TechnicianLookupDto>> HandleAsync(ListTechniciansQuery query, CancellationToken ct) =>
        data.ListTechniciansAsync(ct);
}
