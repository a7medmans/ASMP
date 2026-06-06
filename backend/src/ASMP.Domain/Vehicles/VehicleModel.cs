using ASMP.Domain.Common;

namespace ASMP.Domain.Vehicles;

public sealed class VehicleModel : Entity
{
    public long MakeId { get; set; }
    public string Name { get; set; } = default!;
    public string? NameAr { get; set; }
    public bool IsActive { get; set; } = true;

    public VehicleMake Make { get; set; } = default!;
}
