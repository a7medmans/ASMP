using ASMP.Domain.Common;

namespace ASMP.Domain.Vehicles;

public sealed class VehicleActivity : Entity
{
    public long VehicleId { get; set; }
    public VehicleActivityType Type { get; set; }
    public string Description { get; set; } = default!;
    public long? UserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Vehicle Vehicle { get; set; } = default!;

    public static VehicleActivity Create(long vehicleId, VehicleActivityType type, string description, long? userId) =>
        new()
        {
            VehicleId = vehicleId,
            Type = type,
            Description = description,
            UserId = userId,
            CreatedAt = DateTime.UtcNow,
        };
}

public enum VehicleActivityType : byte
{
    Created = 1,
    Updated = 2,
    Deleted = 3,
    MileageRecorded = 4,
    OilChangeRecorded = 5,
    ServiceRecorded = 6,
}
