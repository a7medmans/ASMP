using ASMP.Domain.Common;

namespace ASMP.Domain.Vehicles;

public sealed class VehicleMake : Entity
{
    public string Name { get; set; } = default!;
    public string? NameAr { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<VehicleModel> Models { get; set; } = [];
}
