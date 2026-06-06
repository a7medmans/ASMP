using ASMP.Application.Abstractions.Persistence;
using ASMP.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Vehicles.Services;

internal static class VehicleCatalogResolver
{
    internal sealed record ResolvedCatalog(long? MakeId, long? ModelId, string? MakeName, string? ModelName);

    internal static async Task<ResolvedCatalog> ResolveAsync(
        IUnitOfWork uow,
        long? makeId,
        long? modelId,
        string? makeName,
        string? modelName,
        CancellationToken ct)
    {
        makeName = Normalize(makeName);
        modelName = Normalize(modelName);

        if (makeId.HasValue)
        {
            var make = await uow.Repository<VehicleMake>().QueryNoTracking()
                .FirstOrDefaultAsync(m => m.Id == makeId.Value, ct);
            if (make is not null)
                makeName ??= make.Name;
        }
        else if (makeName is not null)
        {
            var existingMake = await FindMakeAsync(uow, makeName, ct);
            if (existingMake is not null)
            {
                makeId = existingMake.Id;
                makeName = existingMake.Name;
                ReactivateIfNeeded(uow, existingMake);
            }
            else
            {
                var createdMake = new VehicleMake { Name = makeName, IsActive = true };
                await uow.Repository<VehicleMake>().AddAsync(createdMake, ct);
                await uow.SaveChangesAsync(ct);
                makeId = createdMake.Id;
            }
        }

        if (makeId.HasValue)
        {
            if (modelId.HasValue)
            {
                var model = await uow.Repository<VehicleModel>().QueryNoTracking()
                    .FirstOrDefaultAsync(m => m.Id == modelId.Value, ct);
                if (model is not null)
                    modelName ??= model.Name;
            }
            else if (modelName is not null)
            {
                var existingModel = await FindModelAsync(uow, makeId.Value, modelName, ct);
                if (existingModel is not null)
                {
                    modelId = existingModel.Id;
                    modelName = existingModel.Name;
                    ReactivateIfNeeded(uow, existingModel);
                }
                else
                {
                    var createdModel = new VehicleModel { MakeId = makeId.Value, Name = modelName, IsActive = true };
                    await uow.Repository<VehicleModel>().AddAsync(createdModel, ct);
                    await uow.SaveChangesAsync(ct);
                    modelId = createdModel.Id;
                }
            }
        }

        return new ResolvedCatalog(makeId, modelId, makeName, modelName);
    }

    private static async Task<VehicleMake?> FindMakeAsync(IUnitOfWork uow, string name, CancellationToken ct)
    {
        var key = NameKey(name);
        var makes = await uow.Repository<VehicleMake>().Query().ToListAsync(ct);
        return makes.FirstOrDefault(m =>
            NameKey(m.Name) == key || (m.NameAr is not null && NameKey(m.NameAr) == key));
    }

    private static async Task<VehicleModel?> FindModelAsync(IUnitOfWork uow, long makeId, string name, CancellationToken ct)
    {
        var key = NameKey(name);
        var models = await uow.Repository<VehicleModel>().Query()
            .Where(m => m.MakeId == makeId)
            .ToListAsync(ct);
        return models.FirstOrDefault(m =>
            NameKey(m.Name) == key || (m.NameAr is not null && NameKey(m.NameAr) == key));
    }

    private static void ReactivateIfNeeded(IUnitOfWork uow, VehicleMake make)
    {
        if (make.IsActive) return;
        make.IsActive = true;
        uow.Repository<VehicleMake>().Update(make);
    }

    private static void ReactivateIfNeeded(IUnitOfWork uow, VehicleModel model)
    {
        if (model.IsActive) return;
        model.IsActive = true;
        uow.Repository<VehicleModel>().Update(model);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NameKey(string value) => value.Trim().ToLowerInvariant();
}
