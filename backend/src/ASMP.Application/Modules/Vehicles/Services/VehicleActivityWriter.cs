using ASMP.Application.Abstractions.Persistence;
using ASMP.Domain.Vehicles;

namespace ASMP.Application.Modules.Vehicles.Services;

internal static class VehicleActivityWriter
{
    public static async Task RecordAsync(
        IUnitOfWork uow,
        long vehicleId,
        VehicleActivityType type,
        string description,
        long? userId,
        CancellationToken ct)
    {
        await uow.Repository<VehicleActivity>().AddAsync(
            VehicleActivity.Create(vehicleId, type, description, userId), ct);
    }
}
