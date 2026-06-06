using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Common;
using ASMP.Application.Modules.Vehicles;
using ASMP.Application.Modules.Vehicles.Dtos;
using ASMP.Application.Modules.Vehicles.Mappings;
using ASMP.Domain.Common;
using ASMP.Domain.Customers;
using ASMP.Domain.Sales;
using ASMP.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Vehicles.Queries;

public sealed record ListVehiclesQuery(PagedRequest Request, string? Plate = null, long? CustomerId = null)
    : IQuery<PagedResult<VehicleListItemDto>>;

internal sealed class ListVehiclesQueryHandler(IUnitOfWork uow)
    : IQueryHandler<ListVehiclesQuery, PagedResult<VehicleListItemDto>>
{
    public async Task<PagedResult<VehicleListItemDto>> HandleAsync(ListVehiclesQuery query, CancellationToken ct)
    {
        var request = query.Request;
        var q = from v in uow.Repository<Vehicle>().QueryNoTracking()
                join c in uow.Repository<Customer>().QueryNoTracking() on v.CustomerId equals c.Id
                select new { v, c.DisplayName };

        if (!string.IsNullOrWhiteSpace(query.Plate))
        {
            var normalized = Vehicle.NormalizePlate(query.Plate.Trim());
            q = q.Where(x => x.v.NormalizedPlate.Contains(normalized));
        }

        if (query.CustomerId.HasValue)
            q = q.Where(x => x.v.CustomerId == query.CustomerId.Value);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            var normalizedPlate = Vehicle.NormalizePlate(search);
            q = q.Where(x =>
                EF.Functions.Like(x.v.PlateNumber, $"%{search}%") ||
                EF.Functions.Like(x.v.NormalizedPlate, $"%{normalizedPlate}%") ||
                (x.v.Vin != null && EF.Functions.Like(x.v.Vin, $"%{search.ToUpperInvariant()}%")) ||
                (x.v.MakeName != null && EF.Functions.Like(x.v.MakeName, $"%{search}%")) ||
                (x.v.ModelName != null && EF.Functions.Like(x.v.ModelName, $"%{search}%")) ||
                EF.Functions.Like(x.DisplayName, $"%{search}%"));
        }

        var total = await q.LongCountAsync(ct);

        q = (request.SortBy?.ToLowerInvariant(), request.SortDescending) switch
        {
            ("plate", true) => q.OrderByDescending(x => x.v.PlateNumber),
            ("plate", false) => q.OrderBy(x => x.v.PlateNumber),
            ("mileage", true) => q.OrderByDescending(x => x.v.CurrentMileage),
            ("mileage", false) => q.OrderBy(x => x.v.CurrentMileage),
            _ => q.OrderByDescending(x => x.v.Id),
        };

        var items = await q
            .Skip(request.Skip).Take(request.SafePageSize)
            .Select(x => new VehicleListItemDto(
                x.v.Id, x.v.PublicId, x.v.CustomerId, x.DisplayName,
                x.v.PlateNumber, x.v.MakeName, x.v.ModelName, x.v.ModelYear,
                x.v.Vin, x.v.CurrentMileage, x.v.FuelType, x.v.IsActive, x.v.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<VehicleListItemDto>(items, request.SafePage, request.SafePageSize, total);
    }
}

public sealed record LookupVehiclesQuery(string Query, int Limit = 10) : IQuery<IReadOnlyList<VehicleLookupItemDto>>;

internal sealed class LookupVehiclesQueryHandler(IUnitOfWork uow)
    : IQueryHandler<LookupVehiclesQuery, IReadOnlyList<VehicleLookupItemDto>>
{
    public async Task<IReadOnlyList<VehicleLookupItemDto>> HandleAsync(LookupVehiclesQuery query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query.Query))
            return [];

        var search = query.Query.Trim();
        var normalizedPlate = Vehicle.NormalizePlate(search);
        var limit = query.Limit is < 1 or > 50 ? 10 : query.Limit;

        return await (
            from v in uow.Repository<Vehicle>().QueryNoTracking()
            join c in uow.Repository<Customer>().QueryNoTracking() on v.CustomerId equals c.Id
            where EF.Functions.Like(v.PlateNumber, $"%{search}%")
               || EF.Functions.Like(v.NormalizedPlate, $"%{normalizedPlate}%")
               || (v.Vin != null && EF.Functions.Like(v.Vin, $"%{search.ToUpperInvariant()}%"))
               || EF.Functions.Like(c.DisplayName, $"%{search}%")
            orderby v.PlateNumber
            select new VehicleLookupItemDto(
                v.Id, v.PublicId, v.PlateNumber, v.MakeName, v.ModelName, v.ModelYear, c.DisplayName, v.CustomerId))
            .Take(limit)
            .ToListAsync(ct);
    }
}

public sealed record GetVehicleByPlateQuery(string Plate) : IQuery<Result<VehicleDetailDto>>;

internal sealed class GetVehicleByPlateQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetVehicleByPlateQuery, Result<VehicleDetailDto>>
{
    public async Task<Result<VehicleDetailDto>> HandleAsync(GetVehicleByPlateQuery query, CancellationToken ct)
    {
        var normalized = Vehicle.NormalizePlate(query.Plate);
        if (string.IsNullOrEmpty(normalized))
            return Error.Validation("Vehicle.InvalidPlate", "رقم اللوحة غير صالح");

        var row = await (
            from v in uow.Repository<Vehicle>().QueryNoTracking()
            join c in uow.Repository<Customer>().QueryNoTracking() on v.CustomerId equals c.Id
            where v.NormalizedPlate == normalized
            select new { v, c.DisplayName })
            .FirstOrDefaultAsync(ct);

        return row is null
            ? Error.NotFound("Vehicle.NotFound", "لم تُعثر على مركبة بهذا الرقم")
            : VehicleMapper.ToDetail(row.v, row.DisplayName);
    }
}

public sealed record GetVehicleByIdQuery(long Id) : IQuery<Result<VehicleDetailDto>>;

internal sealed class GetVehicleByIdQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetVehicleByIdQuery, Result<VehicleDetailDto>>
{
    public async Task<Result<VehicleDetailDto>> HandleAsync(GetVehicleByIdQuery query, CancellationToken ct)
    {
        var row = await (
            from v in uow.Repository<Vehicle>().QueryNoTracking()
            join c in uow.Repository<Customer>().QueryNoTracking() on v.CustomerId equals c.Id
            where v.Id == query.Id
            select new { v, c.DisplayName })
            .FirstOrDefaultAsync(ct);

        return row is null
            ? Error.NotFound("Vehicle.NotFound", "المركبة غير موجودة")
            : VehicleMapper.ToDetail(row.v, row.DisplayName);
    }
}

public sealed record GetVehicleProfileQuery(long Id) : IQuery<Result<VehicleProfileDto>>;

internal sealed class GetVehicleProfileQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetVehicleProfileQuery, Result<VehicleProfileDto>>
{
    public async Task<Result<VehicleProfileDto>> HandleAsync(GetVehicleProfileQuery query, CancellationToken ct)
    {
        var row = await (
            from v in uow.Repository<Vehicle>().QueryNoTracking()
            join c in uow.Repository<Customer>().QueryNoTracking() on v.CustomerId equals c.Id
            where v.Id == query.Id
            select new { v, c.DisplayName })
            .FirstOrDefaultAsync(ct);

        if (row is null)
            return Error.NotFound("Vehicle.NotFound", "المركبة غير موجودة");

        var mileageLogs = await uow.Repository<MileageLog>().QueryNoTracking()
            .Where(m => m.VehicleId == query.Id)
            .OrderByDescending(m => m.RecordedAt)
            .Take(10)
            .ToListAsync(ct);

        var activities = await uow.Repository<VehicleActivity>().QueryNoTracking()
            .Where(a => a.VehicleId == query.Id)
            .OrderByDescending(a => a.CreatedAt)
            .Take(20)
            .ToListAsync(ct);

        var totalMileage = await uow.Repository<MileageLog>().QueryNoTracking()
            .LongCountAsync(m => m.VehicleId == query.Id, ct);
        var totalActivities = await uow.Repository<VehicleActivity>().QueryNoTracking()
            .LongCountAsync(a => a.VehicleId == query.Id, ct);

        var totalWorkEvents = await VehicleWorkTimelineBuilder.CountAsync(uow, query.Id, ct);
        var totalInvoices = await VehicleWorkTimelineBuilder.CountInvoicesAsync(uow, query.Id, ct);

        var oil = row.v.EvaluateOilRecommendation(DateOnly.FromDateTime(DateTime.UtcNow));

        return new VehicleProfileDto(
            VehicleMapper.ToDetail(row.v, row.DisplayName),
            VehicleMapper.ToOilDto(oil),
            mileageLogs.Select(VehicleMapper.ToMileageDto).ToList(),
            activities.Select(VehicleMapper.ToActivityDto).ToList(),
            (int)totalMileage,
            (int)totalActivities,
            totalWorkEvents,
            totalInvoices);
    }
}

public sealed record ListVehicleMileageQuery(long VehicleId, PagedRequest Request)
    : IQuery<PagedResult<MileageLogDto>>;

internal sealed class ListVehicleMileageQueryHandler(IUnitOfWork uow)
    : IQueryHandler<ListVehicleMileageQuery, PagedResult<MileageLogDto>>
{
    public async Task<PagedResult<MileageLogDto>> HandleAsync(ListVehicleMileageQuery query, CancellationToken ct)
    {
        var request = query.Request;
        var q = uow.Repository<MileageLog>().QueryNoTracking()
            .Where(m => m.VehicleId == query.VehicleId);

        var total = await q.LongCountAsync(ct);
        var items = await q
            .OrderByDescending(m => m.RecordedAt)
            .Skip(request.Skip).Take(request.SafePageSize)
            .Select(m => new MileageLogDto(m.Id, m.Mileage, m.SourceType, m.RecordedAt, m.RecordedBy))
            .ToListAsync(ct);

        return new PagedResult<MileageLogDto>(items, request.SafePage, request.SafePageSize, total);
    }
}

public sealed record ListVehicleActivityQuery(long VehicleId, PagedRequest Request)
    : IQuery<PagedResult<VehicleActivityDto>>;

internal sealed class ListVehicleActivityQueryHandler(IUnitOfWork uow)
    : IQueryHandler<ListVehicleActivityQuery, PagedResult<VehicleActivityDto>>
{
    public async Task<PagedResult<VehicleActivityDto>> HandleAsync(ListVehicleActivityQuery query, CancellationToken ct)
    {
        var request = query.Request;
        var q = uow.Repository<VehicleActivity>().QueryNoTracking()
            .Where(a => a.VehicleId == query.VehicleId);

        var total = await q.LongCountAsync(ct);
        var items = await q
            .OrderByDescending(a => a.CreatedAt)
            .Skip(request.Skip).Take(request.SafePageSize)
            .Select(a => new VehicleActivityDto(a.Id, a.Type, a.Description, a.UserId, a.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<VehicleActivityDto>(items, request.SafePage, request.SafePageSize, total);
    }
}

public sealed record ListMakesQuery : IQuery<IReadOnlyList<MakeDto>>;

internal sealed class ListMakesQueryHandler(IUnitOfWork uow)
    : IQueryHandler<ListMakesQuery, IReadOnlyList<MakeDto>>
{
    public async Task<IReadOnlyList<MakeDto>> HandleAsync(ListMakesQuery query, CancellationToken ct)
    {
        var makes = await uow.Repository<VehicleMake>().QueryNoTracking()
            .Where(m => m.IsActive)
            .Select(m => new MakeDto(m.Id, m.Name, m.NameAr))
            .ToListAsync(ct);

        return makes
            .OrderBy(m => VehicleMakeModelCatalog.GetMakeSort(m.Name))
            .ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}

public sealed record ListModelsQuery(long MakeId) : IQuery<IReadOnlyList<ModelDto>>;

internal sealed class ListModelsQueryHandler(IUnitOfWork uow)
    : IQueryHandler<ListModelsQuery, IReadOnlyList<ModelDto>>
{
    public async Task<IReadOnlyList<ModelDto>> HandleAsync(ListModelsQuery query, CancellationToken ct) =>
        await uow.Repository<VehicleModel>().QueryNoTracking()
            .Where(m => m.MakeId == query.MakeId && m.IsActive)
            .OrderBy(m => m.Name)
            .Select(m => new ModelDto(m.Id, m.MakeId, m.Name, m.NameAr))
            .ToListAsync(ct);
}

public sealed record GetVehicleStatsQuery : IQuery<VehicleStatsDto>;

internal sealed class GetVehicleStatsQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetVehicleStatsQuery, VehicleStatsDto>
{
    public async Task<VehicleStatsDto> HandleAsync(GetVehicleStatsQuery query, CancellationToken ct)
    {
        var vehicles = await uow.Repository<Vehicle>().QueryNoTracking().ToListAsync(ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var dueSoon = vehicles.Count(v => v.EvaluateOilRecommendation(today).Status == OilChangeStatus.DueSoon);
        var overdue = vehicles.Count(v => v.EvaluateOilRecommendation(today).Status == OilChangeStatus.Overdue);

        return new VehicleStatsDto(
            vehicles.Count,
            vehicles.Count(v => v.IsActive),
            dueSoon,
            overdue);
    }
}
