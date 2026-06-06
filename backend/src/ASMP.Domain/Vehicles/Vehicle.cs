using ASMP.Domain.Common;

namespace ASMP.Domain.Vehicles;

public sealed class Vehicle : Entity, IAuditable, ISoftDelete
{
    public long CustomerId { get; private set; }
    public long? MakeId { get; private set; }
    public long? ModelId { get; private set; }
    public string? MakeName { get; private set; }
    public string? ModelName { get; private set; }
    public short? ModelYear { get; private set; }
    public string PlateNumber { get; private set; } = default!;
    public string NormalizedPlate { get; private set; } = default!;
    public string? PlateRegion { get; private set; }
    public string? Vin { get; private set; }
    public string? Color { get; private set; }
    public FuelType? FuelType { get; private set; }
    public TransmissionType? Transmission { get; private set; }
    public int? CurrentMileage { get; private set; }
    public int? LastServiceMileage { get; private set; }
    public int? LastOilChangeMileage { get; private set; }
    public DateOnly? LastOilChangeDate { get; private set; }
    public int RecommendedOilIntervalKm { get; private set; } = 5000;
    public int RecommendedOilIntervalDays { get; private set; } = 180;
    public string? Notes { get; private set; }
    public bool IsActive { get; private set; } = true;

    public DateTime CreatedAt { get; set; }
    public long? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public long? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public long? DeletedBy { get; set; }

    private Vehicle() { }

    public static Result<Vehicle> Create(
        long customerId,
        string plateNumber,
        string? plateRegion,
        long? makeId,
        long? modelId,
        string? makeName,
        string? modelName,
        short? modelYear,
        string? vin,
        string? color,
        FuelType? fuelType,
        TransmissionType? transmission,
        int? currentMileage,
        int? lastServiceMileage,
        int? lastOilChangeMileage,
        DateOnly? lastOilChangeDate,
        int recommendedOilIntervalKm,
        int recommendedOilIntervalDays,
        string? notes)
    {
        if (customerId <= 0)
            return Error.Validation("Vehicle.CustomerRequired", "العميل مطلوب");

        if (string.IsNullOrWhiteSpace(plateNumber))
            return Error.Validation("Vehicle.PlateRequired", "رقم اللوحة مطلوب");

        if (recommendedOilIntervalKm < 1000)
            return Error.Validation("Vehicle.InvalidOilIntervalKm", "فترة تغيير الزيت بالكيلومتر يجب أن تكون 1000 على الأقل");

        if (recommendedOilIntervalDays < 30)
            return Error.Validation("Vehicle.InvalidOilIntervalDays", "فترة تغيير الزيت بالأيام يجب أن تكون 30 على الأقل");

        var normalized = NormalizePlate(plateNumber);
        if (string.IsNullOrEmpty(normalized))
            return Error.Validation("Vehicle.InvalidPlate", "رقم اللوحة غير صالح");

        if (!string.IsNullOrWhiteSpace(vin) && vin.Trim().Length != 17)
            return Error.Validation("Vehicle.InvalidVin", "رقم الهيكل (VIN) يجب أن يكون 17 حرفاً");

        if (currentMileage is < 0)
            return Error.Validation("Vehicle.InvalidMileage", "قراءة العداد لا يمكن أن تكون سالبة");

        return new Vehicle
        {
            CustomerId = customerId,
            MakeId = makeId,
            ModelId = modelId,
            MakeName = makeName?.Trim(),
            ModelName = modelName?.Trim(),
            ModelYear = modelYear,
            PlateNumber = plateNumber.Trim(),
            NormalizedPlate = normalized,
            PlateRegion = plateRegion?.Trim(),
            Vin = vin?.Trim().ToUpperInvariant(),
            Color = color?.Trim(),
            FuelType = fuelType,
            Transmission = transmission,
            CurrentMileage = currentMileage,
            LastServiceMileage = lastServiceMileage,
            LastOilChangeMileage = lastOilChangeMileage,
            LastOilChangeDate = lastOilChangeDate,
            RecommendedOilIntervalKm = recommendedOilIntervalKm,
            RecommendedOilIntervalDays = recommendedOilIntervalDays,
            Notes = notes?.Trim(),
        };
    }

    public Result Update(
        long customerId,
        string plateNumber,
        string? plateRegion,
        long? makeId,
        long? modelId,
        string? makeName,
        string? modelName,
        short? modelYear,
        string? vin,
        string? color,
        FuelType? fuelType,
        TransmissionType? transmission,
        int? currentMileage,
        int? lastServiceMileage,
        int recommendedOilIntervalKm,
        int recommendedOilIntervalDays,
        string? notes,
        bool isActive)
    {
        if (customerId <= 0)
            return Error.Validation("Vehicle.CustomerRequired", "العميل مطلوب");

        if (string.IsNullOrWhiteSpace(plateNumber))
            return Error.Validation("Vehicle.PlateRequired", "رقم اللوحة مطلوب");

        var normalized = NormalizePlate(plateNumber);
        if (string.IsNullOrEmpty(normalized))
            return Error.Validation("Vehicle.InvalidPlate", "رقم اللوحة غير صالح");

        if (!string.IsNullOrWhiteSpace(vin) && vin.Trim().Length != 17)
            return Error.Validation("Vehicle.InvalidVin", "رقم الهيكل (VIN) يجب أن يكون 17 حرفاً");

        if (currentMileage is < 0)
            return Error.Validation("Vehicle.InvalidMileage", "قراءة العداد لا يمكن أن تكون سالبة");

        CustomerId = customerId;
        MakeId = makeId;
        ModelId = modelId;
        MakeName = makeName?.Trim();
        ModelName = modelName?.Trim();
        ModelYear = modelYear;
        PlateNumber = plateNumber.Trim();
        NormalizedPlate = normalized;
        PlateRegion = plateRegion?.Trim();
        Vin = vin?.Trim().ToUpperInvariant();
        Color = color?.Trim();
        FuelType = fuelType;
        Transmission = transmission;
        CurrentMileage = currentMileage;
        LastServiceMileage = lastServiceMileage;
        RecommendedOilIntervalKm = recommendedOilIntervalKm;
        RecommendedOilIntervalDays = recommendedOilIntervalDays;
        Notes = notes?.Trim();
        IsActive = isActive;
        return Result.Success();
    }

    public Result RecordMileage(int mileage)
    {
        if (mileage < 0)
            return Error.Validation("Vehicle.InvalidMileage", "قراءة العداد لا يمكن أن تكون سالبة");
        if (CurrentMileage.HasValue && mileage < CurrentMileage.Value)
            return Error.Validation("Vehicle.MileageDecrease", "قراءة العداد الجديدة يجب أن تكون أكبر من أو تساوي القراءة الحالية");

        CurrentMileage = mileage;
        return Result.Success();
    }

    public Result RecordOilChange(int mileage, DateOnly date)
    {
        var mileageResult = RecordMileage(mileage);
        if (mileageResult.IsFailure) return mileageResult;

        LastOilChangeMileage = mileage;
        LastOilChangeDate = date;
        return Result.Success();
    }

    public OilRecommendation EvaluateOilRecommendation(DateOnly today)
    {
        if (!LastOilChangeMileage.HasValue && !LastOilChangeDate.HasValue)
        {
            return new OilRecommendation(
                OilChangeStatus.Unknown,
                null, null, null, null,
                "لا توجد بيانات تغيير زيت سابقة — يُنصح بتسجيل آخر تغيير زيت");
        }

        int? kmUntilDue = null;
        int? nextDueMileage = null;
        if (LastOilChangeMileage.HasValue)
        {
            nextDueMileage = LastOilChangeMileage.Value + RecommendedOilIntervalKm;
            if (CurrentMileage.HasValue)
                kmUntilDue = nextDueMileage.Value - CurrentMileage.Value;
        }

        int? daysUntilDue = null;
        DateOnly? nextDueDate = null;
        if (LastOilChangeDate.HasValue)
        {
            nextDueDate = LastOilChangeDate.Value.AddDays(RecommendedOilIntervalDays);
            daysUntilDue = nextDueDate.Value.DayNumber - today.DayNumber;
        }

        var overdueByKm = kmUntilDue is < 0;
        var overdueByDays = daysUntilDue is < 0;
        var dueSoonByKm = kmUntilDue is >= 0 and <= 500;
        var dueSoonByDays = daysUntilDue is >= 0 and <= 14;

        if (overdueByKm || overdueByDays)
        {
            return new OilRecommendation(
                OilChangeStatus.Overdue,
                kmUntilDue, daysUntilDue, nextDueMileage, nextDueDate,
                "تغيير الزيت متأخر — يُنصح بالصيانة فوراً");
        }

        if (dueSoonByKm || dueSoonByDays)
        {
            return new OilRecommendation(
                OilChangeStatus.DueSoon,
                kmUntilDue, daysUntilDue, nextDueMileage, nextDueDate,
                "تغيير الزيت قريب — يُنصح بالحجز");
        }

        return new OilRecommendation(
            OilChangeStatus.Ok,
            kmUntilDue, daysUntilDue, nextDueMileage, nextDueDate,
            "حالة الزيت جيدة");
    }

    public void SoftDelete(long? userId)
    {
        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        DeletedBy = userId;
    }

    public static string NormalizePlate(string plate)
    {
        if (string.IsNullOrWhiteSpace(plate)) return string.Empty;
        return new string(plate.Where(c => char.IsLetterOrDigit(c)).ToArray()).ToUpperInvariant();
    }
}

public enum FuelType : byte
{
    Gasoline = 1,
    Diesel = 2,
    Hybrid = 3,
    Electric = 4,
}

public enum TransmissionType : byte
{
    Manual = 1,
    Automatic = 2,
}

public enum OilChangeStatus : byte
{
    Unknown = 0,
    Ok = 1,
    DueSoon = 2,
    Overdue = 3,
}

public sealed record OilRecommendation(
    OilChangeStatus Status,
    int? KmUntilDue,
    int? DaysUntilDue,
    int? NextDueMileage,
    DateOnly? NextDueDate,
    string Message);
