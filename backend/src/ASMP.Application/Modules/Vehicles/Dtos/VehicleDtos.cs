using ASMP.Domain.Vehicles;

namespace ASMP.Application.Modules.Vehicles.Dtos;

public sealed record VehicleListItemDto(
    long Id,
    Guid PublicId,
    long CustomerId,
    string CustomerName,
    string PlateNumber,
    string? MakeName,
    string? ModelName,
    short? ModelYear,
    string? Vin,
    int? CurrentMileage,
    FuelType? FuelType,
    bool IsActive,
    DateTime CreatedAt);

public sealed record VehicleDetailDto(
    long Id,
    Guid PublicId,
    long CustomerId,
    string CustomerName,
    long? MakeId,
    long? ModelId,
    string? MakeName,
    string? ModelName,
    short? ModelYear,
    string PlateNumber,
    string? PlateRegion,
    string? Vin,
    string? Color,
    FuelType? FuelType,
    TransmissionType? Transmission,
    int? CurrentMileage,
    int? LastServiceMileage,
    int? LastOilChangeMileage,
    DateOnly? LastOilChangeDate,
    int RecommendedOilIntervalKm,
    int RecommendedOilIntervalDays,
    string? Notes,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record VehicleLookupItemDto(
    long Id,
    Guid PublicId,
    string PlateNumber,
    string? MakeName,
    string? ModelName,
    short? ModelYear,
    string CustomerName,
    long CustomerId);

public sealed record MakeDto(long Id, string Name, string? NameAr);

public sealed record ModelDto(long Id, long MakeId, string Name, string? NameAr);

public sealed record MileageLogDto(
    long Id,
    int Mileage,
    MileageSourceType SourceType,
    DateTime RecordedAt,
    long? RecordedBy);

public sealed record VehicleActivityDto(
    long Id,
    VehicleActivityType Type,
    string Description,
    long? UserId,
    DateTime CreatedAt);

public sealed record OilRecommendationDto(
    OilChangeStatus Status,
    int? KmUntilDue,
    int? DaysUntilDue,
    int? NextDueMileage,
    DateOnly? NextDueDate,
    string Message);

public enum VehicleWorkEventType : byte
{
    Visit = 1,
    ServiceOrder = 2,
    OilChange = 3,
    Sale = 4,
}

public enum VehicleWorkLineCategory : byte
{
    General = 1,
    Oil = 2,
    Filters = 3,
    Tires = 4,
    Brakes = 5,
    AC = 6,
    Battery = 7,
    Electrical = 8,
    Engine = 9,
    Transmission = 10,
    Suspension = 11,
    Cooling = 12,
    Fluids = 13,
    Parts = 14,
    Labor = 15,
    Diagnostic = 16,
    Body = 17,
}

/// <summary>Filter sentinel values for work-timeline queries (100+).</summary>
public enum VehicleWorkTimelineFilter : byte
{
    Visit = 100,
    ServiceOrder = 101,
    OilChange = 102,
    Sale = 103,
}

public sealed record VehicleWorkLineGroupDto(
    VehicleWorkLineCategory Category,
    string CategoryLabel,
    IReadOnlyList<string> Items,
    decimal Total);

public sealed record VehicleWorkTimelineItemDto(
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
    long? LinkedInvoiceId = null,
    string? LinkedInvoiceNumber = null);

public sealed record VehicleProfileDto(
    VehicleDetailDto Vehicle,
    OilRecommendationDto OilRecommendation,
    IReadOnlyList<MileageLogDto> RecentMileageLogs,
    IReadOnlyList<VehicleActivityDto> RecentActivity,
    int TotalMileageLogs,
    int TotalActivities,
    int TotalWorkEvents,
    int TotalInvoices);

public sealed record CreateVehicleRequest(
    long CustomerId,
    string PlateNumber,
    string? PlateRegion,
    long? MakeId,
    long? ModelId,
    string? MakeName,
    string? ModelName,
    short? ModelYear,
    string? Vin,
    string? Color,
    FuelType? FuelType,
    TransmissionType? Transmission,
    int? CurrentMileage,
    int? LastServiceMileage,
    int? LastOilChangeMileage,
    DateOnly? LastOilChangeDate,
    int RecommendedOilIntervalKm = 5000,
    int RecommendedOilIntervalDays = 180,
    string? Notes = null);

public sealed record UpdateVehicleRequest(
    long CustomerId,
    string PlateNumber,
    string? PlateRegion,
    long? MakeId,
    long? ModelId,
    string? MakeName,
    string? ModelName,
    short? ModelYear,
    string? Vin,
    string? Color,
    FuelType? FuelType,
    TransmissionType? Transmission,
    int? CurrentMileage,
    int? LastServiceMileage,
    int RecommendedOilIntervalKm,
    int RecommendedOilIntervalDays,
    string? Notes,
    bool IsActive);

public sealed record RecordMileageRequest(int Mileage, string? Notes = null);

public sealed record RecordOilChangeRequest(int Mileage, DateOnly Date, string? Notes = null);

public sealed record VehicleStatsDto(
    int TotalVehicles,
    int ActiveVehicles,
    int OilDueSoonCount,
    int OilOverdueCount);
