using ASMP.Application.Modules.Vehicles.Dtos;
using ASMP.Domain.Vehicles;

namespace ASMP.Application.Modules.Vehicles.Mappings;

internal static class VehicleMapper
{
    public static VehicleDetailDto ToDetail(Vehicle v, string customerName) => new(
        v.Id, v.PublicId, v.CustomerId, customerName,
        v.MakeId, v.ModelId, v.MakeName, v.ModelName, v.ModelYear,
        v.PlateNumber, v.PlateRegion, v.Vin, v.Color,
        v.FuelType, v.Transmission,
        v.CurrentMileage, v.LastServiceMileage,
        v.LastOilChangeMileage, v.LastOilChangeDate,
        v.RecommendedOilIntervalKm, v.RecommendedOilIntervalDays,
        v.Notes, v.IsActive, v.CreatedAt, v.UpdatedAt);

    public static OilRecommendationDto ToOilDto(OilRecommendation r) => new(
        r.Status, r.KmUntilDue, r.DaysUntilDue, r.NextDueMileage, r.NextDueDate, r.Message);

    public static MileageLogDto ToMileageDto(MileageLog log) => new(
        log.Id, log.Mileage, log.SourceType, log.RecordedAt, log.RecordedBy);

    public static VehicleActivityDto ToActivityDto(VehicleActivity a) => new(
        a.Id, a.Type, a.Description, a.UserId, a.CreatedAt);
}
