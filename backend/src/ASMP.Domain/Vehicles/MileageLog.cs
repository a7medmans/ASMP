using ASMP.Domain.Common;

namespace ASMP.Domain.Vehicles;

public sealed class MileageLog : Entity
{
    public long VehicleId { get; set; }
    public long? BranchId { get; set; }
    public int Mileage { get; set; }
    public MileageSourceType SourceType { get; set; }
    public long? SourceId { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
    public long? RecordedBy { get; set; }

    public Vehicle Vehicle { get; set; } = default!;

    public static MileageLog Create(long vehicleId, int mileage, MileageSourceType sourceType, long? sourceId, long? userId, long? branchId = null) =>
        new()
        {
            VehicleId = vehicleId,
            Mileage = mileage,
            SourceType = sourceType,
            SourceId = sourceId,
            RecordedBy = userId,
            BranchId = branchId,
            RecordedAt = DateTime.UtcNow,
        };
}

public enum MileageSourceType : byte
{
    Manual = 1,
    ServiceOrder = 2,
    OilChange = 3,
    Registration = 4,
}
