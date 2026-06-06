using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Modules.Workshop.Dtos;
using ASMP.Domain.Auth;
using ASMP.Domain.Common;
using ASMP.Domain.Workshop;
using ASMP.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Persistence;

internal sealed class WorkshopDataAccess(AsmpDbContext db) : IWorkshopDataAccess
{
    private static readonly VisitStatus[] ActiveVisitStatuses =
        [VisitStatus.CheckedIn, VisitStatus.InProgress, VisitStatus.AwaitingApproval];

    private static readonly ServiceOrderStatus[] OpenOrderStatuses =
    [
        ServiceOrderStatus.Draft, ServiceOrderStatus.Scheduled, ServiceOrderStatus.InProgress,
        ServiceOrderStatus.AwaitingParts, ServiceOrderStatus.AwaitingApproval, ServiceOrderStatus.QualityCheck,
    ];

    public async Task<string> NextVisitNumberAsync(long branchId, CancellationToken ct = default)
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"V-{year}-";
        var last = await db.Visits
            .Where(v => v.BranchId == branchId && v.VisitNumber.StartsWith(prefix))
            .OrderByDescending(v => v.VisitNumber)
            .Select(v => v.VisitNumber)
            .FirstOrDefaultAsync(ct);

        var seq = 1;
        if (last is not null && last.Length > prefix.Length && int.TryParse(last[prefix.Length..], out var n))
            seq = n + 1;

        return $"{prefix}{seq:D5}";
    }

    public async Task<string> NextServiceOrderNumberAsync(long branchId, CancellationToken ct = default)
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"SO-{year}-";
        var last = await db.ServiceOrders
            .Where(o => o.BranchId == branchId && o.OrderNumber.StartsWith(prefix))
            .OrderByDescending(o => o.OrderNumber)
            .Select(o => o.OrderNumber)
            .FirstOrDefaultAsync(ct);

        var seq = 1;
        if (last is not null && last.Length > prefix.Length && int.TryParse(last[prefix.Length..], out var n))
            seq = n + 1;

        return $"{prefix}{seq:D5}";
    }

    public async Task<WorkshopDashboardDto> GetDashboardAsync(IReadOnlyList<long> branchIds, CancellationToken ct = default)
    {
        if (branchIds.Count == 0)
            return new WorkshopDashboardDto(0, 0, 0, 0, 0, [], [], []);

        var today = DateTime.UtcNow.Date;

        var activeVisits = await db.Visits.AsNoTracking()
            .CountAsync(v => branchIds.Contains(v.BranchId) && ActiveVisitStatuses.Contains(v.Status), ct);

        var openOrders = await db.ServiceOrders.AsNoTracking()
            .CountAsync(o => branchIds.Contains(o.BranchId) && OpenOrderStatuses.Contains(o.Status), ct);

        var inProgress = await db.ServiceOrders.AsNoTracking()
            .CountAsync(o => branchIds.Contains(o.BranchId) && o.Status == ServiceOrderStatus.InProgress, ct);

        var awaitingParts = await db.ServiceOrders.AsNoTracking()
            .CountAsync(o => branchIds.Contains(o.BranchId) && o.Status == ServiceOrderStatus.AwaitingParts, ct);

        var completedToday = await db.ServiceOrders.AsNoTracking()
            .CountAsync(o => branchIds.Contains(o.BranchId) &&
                o.CompletedAt.HasValue && o.CompletedAt.Value.Date == today, ct);

        var occupiedBayIds = await db.ServiceOrders.AsNoTracking()
            .Where(o => branchIds.Contains(o.BranchId) && o.BayId != null && OpenOrderStatuses.Contains(o.Status))
            .Select(o => o.BayId!.Value)
            .Distinct()
            .ToListAsync(ct);

        var bayOrders = await db.ServiceOrders.AsNoTracking()
            .Where(o => branchIds.Contains(o.BranchId) && o.BayId != null && OpenOrderStatuses.Contains(o.Status))
            .Select(o => new { o.BayId, o.OrderNumber })
            .ToListAsync(ct);

        var bayRows = await db.WorkshopBays.AsNoTracking()
            .Where(b => branchIds.Contains(b.BranchId) && b.IsActive)
            .OrderBy(b => b.SortOrder).ThenBy(b => b.BayNumber)
            .Select(b => new { b.Id, b.Name, b.BayNumber })
            .ToListAsync(ct);

        var bays = bayRows.Select(b =>
        {
            var order = bayOrders.FirstOrDefault(x => x.BayId == b.Id);
            return new BayStatusDto(b.Id, b.Name, b.BayNumber, occupiedBayIds.Contains(b.Id), order?.OrderNumber);
        }).ToList();

        var byStatus = await db.ServiceOrders.AsNoTracking()
            .Where(o => branchIds.Contains(o.BranchId) && OpenOrderStatuses.Contains(o.Status))
            .GroupBy(o => o.Status)
            .Select(g => new StatusCountDto((byte)g.Key, g.Count()))
            .ToListAsync(ct);

        var recent = await db.ServiceOrders.AsNoTracking()
            .Where(o => branchIds.Contains(o.BranchId))
            .OrderByDescending(o => o.CreatedAt)
            .Take(8)
            .Select(o => new RecentServiceOrderDto(
                o.Id, o.PublicId, o.OrderNumber, ((byte)o.Status).ToString(),
                o.Visit.Vehicle.PlateNumber,
                o.AssignedTechnicianId != null
                    ? db.Users.Where(u => u.Id == o.AssignedTechnicianId).Select(u => u.FullName ?? u.UserName!).FirstOrDefault()
                    : null,
                o.GrandTotal))
            .ToListAsync(ct);

        return new WorkshopDashboardDto(
            activeVisits, openOrders, inProgress, awaitingParts, completedToday,
            bays, byStatus, recent);
    }

    public async Task<VehicleServiceHistoryDto> GetVehicleHistoryAsync(long vehicleId, CancellationToken ct = default)
    {
        var plate = await db.Vehicles.AsNoTracking()
            .Where(v => v.Id == vehicleId)
            .Select(v => v.PlateNumber)
            .FirstOrDefaultAsync(ct) ?? "";

        var visits = await db.Visits.AsNoTracking()
            .Where(v => v.VehicleId == vehicleId)
            .OrderByDescending(v => v.CheckInAt)
            .Select(v => new VehicleHistoryVisitDto(
                v.Id, v.VisitNumber, v.CheckInAt, v.MileageIn,
                v.ServiceOrders.Select(o => new VehicleHistoryOrderDto(
                    o.Id, o.OrderNumber, (byte)o.Status, o.GrandTotal, o.CreatedAt, o.SalesInvoiceId)).ToList()))
            .ToListAsync(ct);

        return new VehicleServiceHistoryDto(vehicleId, plate, visits);
    }

    public async Task RecalculateServiceOrderTotalsAsync(long serviceOrderId, CancellationToken ct = default)
    {
        var order = await db.ServiceOrders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == serviceOrderId, ct);
        if (order is null) return;

        order.LaborTotal = order.Lines.Where(l => l.LineType == ServiceOrderLineType.Labor).Sum(l => l.LineTotal);
        order.PartsTotal = order.Lines.Where(l => l.LineType == ServiceOrderLineType.Part).Sum(l => l.LineTotal);
        order.TaxAmount = order.Lines.Sum(l => l.TaxAmount);
        order.GrandTotal = Math.Max(0, order.LaborTotal + order.PartsTotal - order.DiscountAmount);

        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<TechnicianLookupDto>> ListTechniciansAsync(CancellationToken ct = default)
    {
        var roleId = await db.Roles.AsNoTracking()
            .Where(r => r.Name == SystemRoles.Technician)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(ct);

        if (roleId == 0)
            return [];

        return await db.UserRoles.AsNoTracking()
            .Where(ur => ur.RoleId == roleId)
            .Join(db.Users.AsNoTracking(), ur => ur.UserId, u => u.Id, (ur, u) => u)
            .Where(u => u.IsActive)
            .OrderBy(u => u.FullName ?? u.UserName)
            .Select(u => new TechnicianLookupDto(u.Id, u.FullName ?? u.UserName!, u.UserName!))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<WorkshopBayDto>> ListBaysAsync(long branchId, CancellationToken ct = default)
    {
        var occupied = await db.ServiceOrders.AsNoTracking()
            .Where(o => o.BranchId == branchId && o.BayId != null &&
                (o.Status == ServiceOrderStatus.InProgress || o.Status == ServiceOrderStatus.Scheduled ||
                 o.Status == ServiceOrderStatus.AwaitingParts))
            .Select(o => o.BayId!.Value)
            .Distinct()
            .ToListAsync(ct);

        return await db.WorkshopBays.AsNoTracking()
            .Where(b => b.BranchId == branchId && b.IsActive)
            .OrderBy(b => b.SortOrder).ThenBy(b => b.BayNumber)
            .Select(b => new WorkshopBayDto(b.Id, b.BayNumber, b.Name, (byte)b.BayType, b.IsActive, occupied.Contains(b.Id)))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<WorkshopServiceDto>> ListServicesAsync(bool? activeOnly, CancellationToken ct = default)
    {
        var q = db.WorkshopServices.AsNoTracking();
        if (activeOnly == true) q = q.Where(s => s.IsActive);
        return await q.OrderBy(s => s.SortOrder).ThenBy(s => s.Name)
            .Select(s => new WorkshopServiceDto(s.Id, s.Code, s.Name, s.NameAr, s.DefaultHours, s.DefaultPrice, s.TaxRate, s.IsActive))
            .ToListAsync(ct);
    }

    public async Task<InspectionTemplateDto?> GetInspectionTemplateAsync(int? templateId, CancellationToken ct = default)
    {
        var q = db.InspectionTemplates.AsNoTracking().Where(t => t.IsActive);
        if (templateId.HasValue) q = q.Where(t => t.Id == templateId);

        return await q.OrderBy(t => t.SortOrder)
            .Select(t => new InspectionTemplateDto(
                t.Id, t.Name,
                t.Items.OrderBy(i => i.SortOrder).Select(i => new InspectionTemplateItemDto(i.Id, i.Category, i.ItemName, i.SortOrder)).ToList()))
            .FirstOrDefaultAsync(ct);
    }

    public Task<WorkshopServiceCatalog?> GetServiceByIdAsync(int id, CancellationToken ct = default) =>
        db.WorkshopServices.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<Result<WorkshopServiceDto>> UpsertServiceAsync(int? id, UpsertWorkshopServiceRequest req, CancellationToken ct = default)
    {
        var code = req.Code.Trim().ToUpperInvariant();
        var exists = await db.WorkshopServices.AnyAsync(s => s.Code == code && (!id.HasValue || s.Id != id.Value), ct);
        if (exists)
            return Error.Validation("Service.DuplicateCode", "رمز الخدمة مستخدم مسبقاً");

        WorkshopServiceCatalog entity;
        if (id.HasValue)
        {
            entity = await db.WorkshopServices.FirstOrDefaultAsync(s => s.Id == id.Value, ct);
            if (entity is null)
                return Error.NotFound("Service.NotFound", "الخدمة غير موجودة");
            entity.Code = code;
            entity.Name = req.Name.Trim();
            entity.NameAr = req.NameAr?.Trim();
            entity.DefaultHours = req.DefaultHours;
            entity.DefaultPrice = req.DefaultPrice;
            entity.TaxRate = req.TaxRate;
            entity.IsActive = req.IsActive;
        }
        else
        {
            entity = new WorkshopServiceCatalog
            {
                Code = code,
                Name = req.Name.Trim(),
                NameAr = req.NameAr?.Trim(),
                DefaultHours = req.DefaultHours,
                DefaultPrice = req.DefaultPrice,
                TaxRate = req.TaxRate,
                IsActive = req.IsActive,
            };
            db.WorkshopServices.Add(entity);
        }

        await db.SaveChangesAsync(ct);
        return new WorkshopServiceDto(entity.Id, entity.Code, entity.Name, entity.NameAr, entity.DefaultHours, entity.DefaultPrice, entity.TaxRate, entity.IsActive);
    }

    public async Task<Dictionary<long, string>> GetUserDisplayNamesAsync(IEnumerable<long> userIds, CancellationToken ct = default)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return [];

        return await db.Users.AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName ?? u.UserName ?? u.Id.ToString(), ct);
    }
}
