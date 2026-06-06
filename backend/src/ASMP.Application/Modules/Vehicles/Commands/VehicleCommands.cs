using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Modules.Vehicles.Dtos;
using ASMP.Application.Modules.Vehicles.Mappings;
using ASMP.Application.Modules.Vehicles.Services;
using ASMP.Domain.Common;
using ASMP.Domain.Customers;
using ASMP.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Vehicles.Commands;

public sealed record CreateVehicleCommand(CreateVehicleRequest Request, long? UserId)
    : ICommand<Result<VehicleDetailDto>>;

internal sealed class CreateVehicleCommandHandler(IUnitOfWork uow)
    : ICommandHandler<CreateVehicleCommand, Result<VehicleDetailDto>>
{
    public async Task<Result<VehicleDetailDto>> HandleAsync(CreateVehicleCommand command, CancellationToken ct)
    {
        var req = command.Request;
        var customer = await uow.Repository<Customer>().GetByIdAsync(req.CustomerId, ct);
        if (customer is null)
            return Error.NotFound("Customer.NotFound", "العميل غير موجود");

        var duplicate = await uow.Repository<Vehicle>().QueryNoTracking()
            .AnyAsync(v => v.NormalizedPlate == Vehicle.NormalizePlate(req.PlateNumber), ct);
        if (duplicate)
            return Error.Conflict("Vehicle.DuplicatePlate", "رقم اللوحة مسجّل مسبقاً");

        if (!string.IsNullOrWhiteSpace(req.Vin))
        {
            var dupVin = await uow.Repository<Vehicle>().QueryNoTracking()
                .AnyAsync(v => v.Vin == req.Vin.Trim().ToUpperInvariant(), ct);
            if (dupVin)
                return Error.Conflict("Vehicle.DuplicateVin", "رقم الهيكل (VIN) مسجّل مسبقاً");
        }

        var catalog = await VehicleCatalogResolver.ResolveAsync(
            uow, req.MakeId, req.ModelId, req.MakeName, req.ModelName, ct);

        var result = Vehicle.Create(
            req.CustomerId, req.PlateNumber, req.PlateRegion,
            catalog.MakeId, catalog.ModelId, catalog.MakeName, catalog.ModelName, req.ModelYear,
            req.Vin, req.Color, req.FuelType, req.Transmission,
            req.CurrentMileage, req.LastServiceMileage,
            req.LastOilChangeMileage, req.LastOilChangeDate,
            req.RecommendedOilIntervalKm, req.RecommendedOilIntervalDays, req.Notes);

        if (result.IsFailure) return result.Error;

        var vehicle = result.Value!;
        vehicle.CreatedBy = command.UserId;
        await uow.Repository<Vehicle>().AddAsync(vehicle, ct);
        await uow.SaveChangesAsync(ct);

        if (req.CurrentMileage.HasValue)
        {
            await uow.Repository<MileageLog>().AddAsync(
                MileageLog.Create(vehicle.Id, req.CurrentMileage.Value, MileageSourceType.Registration, null, command.UserId), ct);
        }

        await VehicleActivityWriter.RecordAsync(
            uow, vehicle.Id, VehicleActivityType.Created,
            $"تم تسجيل المركبة «{vehicle.PlateNumber}»", command.UserId, ct);
        await uow.SaveChangesAsync(ct);

        return VehicleMapper.ToDetail(vehicle, customer.DisplayName);
    }
}

public sealed record UpdateVehicleCommand(long Id, UpdateVehicleRequest Request, long? UserId)
    : ICommand<Result<VehicleDetailDto>>;

internal sealed class UpdateVehicleCommandHandler(IUnitOfWork uow)
    : ICommandHandler<UpdateVehicleCommand, Result<VehicleDetailDto>>
{
    public async Task<Result<VehicleDetailDto>> HandleAsync(UpdateVehicleCommand command, CancellationToken ct)
    {
        var vehicle = await uow.Repository<Vehicle>().GetByIdAsync(command.Id, ct);
        if (vehicle is null)
            return Error.NotFound("Vehicle.NotFound", "المركبة غير موجودة");

        var req = command.Request;
        var customer = await uow.Repository<Customer>().GetByIdAsync(req.CustomerId, ct);
        if (customer is null)
            return Error.NotFound("Customer.NotFound", "العميل غير موجود");

        var normalized = Vehicle.NormalizePlate(req.PlateNumber);
        var duplicate = await uow.Repository<Vehicle>().QueryNoTracking()
            .AnyAsync(v => v.NormalizedPlate == normalized && v.Id != command.Id, ct);
        if (duplicate)
            return Error.Conflict("Vehicle.DuplicatePlate", "رقم اللوحة مسجّل مسبقاً");

        if (!string.IsNullOrWhiteSpace(req.Vin))
        {
            var vin = req.Vin.Trim().ToUpperInvariant();
            var dupVin = await uow.Repository<Vehicle>().QueryNoTracking()
                .AnyAsync(v => v.Vin == vin && v.Id != command.Id, ct);
            if (dupVin)
                return Error.Conflict("Vehicle.DuplicateVin", "رقم الهيكل (VIN) مسجّل مسبقاً");
        }

        var catalog = await VehicleCatalogResolver.ResolveAsync(
            uow, req.MakeId, req.ModelId, req.MakeName, req.ModelName, ct);

        var update = vehicle.Update(
            req.CustomerId, req.PlateNumber, req.PlateRegion,
            catalog.MakeId, catalog.ModelId, catalog.MakeName, catalog.ModelName, req.ModelYear,
            req.Vin, req.Color, req.FuelType, req.Transmission,
            req.CurrentMileage, req.LastServiceMileage,
            req.RecommendedOilIntervalKm, req.RecommendedOilIntervalDays,
            req.Notes, req.IsActive);

        if (update.IsFailure) return update.Error;

        vehicle.UpdatedBy = command.UserId;
        uow.Repository<Vehicle>().Update(vehicle);
        await VehicleActivityWriter.RecordAsync(
            uow, vehicle.Id, VehicleActivityType.Updated,
            $"تم تحديث بيانات المركبة «{vehicle.PlateNumber}»", command.UserId, ct);
        await uow.SaveChangesAsync(ct);

        return VehicleMapper.ToDetail(vehicle, customer.DisplayName);
    }
}

public sealed record DeleteVehicleCommand(long Id, long? UserId) : ICommand<Result>;

internal sealed class DeleteVehicleCommandHandler(IUnitOfWork uow)
    : ICommandHandler<DeleteVehicleCommand, Result>
{
    public async Task<Result> HandleAsync(DeleteVehicleCommand command, CancellationToken ct)
    {
        var vehicle = await uow.Repository<Vehicle>().GetByIdAsync(command.Id, ct);
        if (vehicle is null)
            return Error.NotFound("Vehicle.NotFound", "المركبة غير موجودة");

        var plate = vehicle.PlateNumber;
        vehicle.SoftDelete(command.UserId);
        uow.Repository<Vehicle>().Update(vehicle);
        await VehicleActivityWriter.RecordAsync(
            uow, vehicle.Id, VehicleActivityType.Deleted,
            $"تم حذف المركبة «{plate}»", command.UserId, ct);
        await uow.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed record RecordVehicleMileageCommand(long Id, RecordMileageRequest Request, long? UserId)
    : ICommand<Result<VehicleDetailDto>>;

internal sealed class RecordVehicleMileageCommandHandler(IUnitOfWork uow)
    : ICommandHandler<RecordVehicleMileageCommand, Result<VehicleDetailDto>>
{
    public async Task<Result<VehicleDetailDto>> HandleAsync(RecordVehicleMileageCommand command, CancellationToken ct)
    {
        var vehicle = await uow.Repository<Vehicle>().GetByIdAsync(command.Id, ct);
        if (vehicle is null)
            return Error.NotFound("Vehicle.NotFound", "المركبة غير موجودة");

        var result = vehicle.RecordMileage(command.Request.Mileage);
        if (result.IsFailure) return result.Error;

        vehicle.UpdatedBy = command.UserId;
        uow.Repository<Vehicle>().Update(vehicle);
        await uow.Repository<MileageLog>().AddAsync(
            MileageLog.Create(vehicle.Id, command.Request.Mileage, MileageSourceType.Manual, null, command.UserId), ct);
        await VehicleActivityWriter.RecordAsync(
            uow, vehicle.Id, VehicleActivityType.MileageRecorded,
            $"تم تسجيل قراءة عداد: {command.Request.Mileage:N0} كم", command.UserId, ct);
        await uow.SaveChangesAsync(ct);

        var customerName = await uow.Repository<Customer>().QueryNoTracking()
            .Where(c => c.Id == vehicle.CustomerId)
            .Select(c => c.DisplayName)
            .FirstAsync(ct);

        return VehicleMapper.ToDetail(vehicle, customerName);
    }
}

public sealed record RecordOilChangeCommand(long Id, RecordOilChangeRequest Request, long? UserId)
    : ICommand<Result<VehicleDetailDto>>;

internal sealed class RecordOilChangeCommandHandler(IUnitOfWork uow)
    : ICommandHandler<RecordOilChangeCommand, Result<VehicleDetailDto>>
{
    public async Task<Result<VehicleDetailDto>> HandleAsync(RecordOilChangeCommand command, CancellationToken ct)
    {
        var vehicle = await uow.Repository<Vehicle>().GetByIdAsync(command.Id, ct);
        if (vehicle is null)
            return Error.NotFound("Vehicle.NotFound", "المركبة غير موجودة");

        var result = vehicle.RecordOilChange(command.Request.Mileage, command.Request.Date);
        if (result.IsFailure) return result.Error;

        vehicle.UpdatedBy = command.UserId;
        uow.Repository<Vehicle>().Update(vehicle);
        await uow.Repository<MileageLog>().AddAsync(
            MileageLog.Create(vehicle.Id, command.Request.Mileage, MileageSourceType.OilChange, null, command.UserId), ct);
        await VehicleActivityWriter.RecordAsync(
            uow, vehicle.Id, VehicleActivityType.OilChangeRecorded,
            $"تم تسجيل تغيير زيت عند {command.Request.Mileage:N0} كم", command.UserId, ct);
        await uow.SaveChangesAsync(ct);

        var customerName = await uow.Repository<Customer>().QueryNoTracking()
            .Where(c => c.Id == vehicle.CustomerId)
            .Select(c => c.DisplayName)
            .FirstAsync(ct);

        return VehicleMapper.ToDetail(vehicle, customerName);
    }
}
