using ASMP.Application.Modules.Vehicles.Commands;
using FluentValidation;

namespace ASMP.Application.Modules.Vehicles.Validators;

public sealed class CreateVehicleValidator : AbstractValidator<CreateVehicleCommand>
{
    public CreateVehicleValidator()
    {
        RuleFor(x => x.Request.CustomerId)
            .GreaterThan(0).WithMessage("العميل مطلوب");

        RuleFor(x => x.Request.PlateNumber)
            .NotEmpty().WithMessage("رقم اللوحة مطلوب")
            .MaximumLength(20);

        RuleFor(x => x.Request.Vin)
            .Length(17).When(x => !string.IsNullOrWhiteSpace(x.Request.Vin))
            .WithMessage("رقم الهيكل (VIN) يجب أن يكون 17 حرفاً");

        RuleFor(x => x.Request.RecommendedOilIntervalKm)
            .GreaterThanOrEqualTo(1000).WithMessage("فترة تغيير الزيت بالكيلومتر يجب أن تكون 1000 على الأقل");

        RuleFor(x => x.Request.RecommendedOilIntervalDays)
            .GreaterThanOrEqualTo(30).WithMessage("فترة تغيير الزيت بالأيام يجب أن تكون 30 على الأقل");
    }
}

public sealed class UpdateVehicleValidator : AbstractValidator<UpdateVehicleCommand>
{
    public UpdateVehicleValidator()
    {
        RuleFor(x => x.Request.CustomerId)
            .GreaterThan(0).WithMessage("العميل مطلوب");

        RuleFor(x => x.Request.PlateNumber)
            .NotEmpty().WithMessage("رقم اللوحة مطلوب")
            .MaximumLength(20);

        RuleFor(x => x.Request.Vin)
            .Length(17).When(x => !string.IsNullOrWhiteSpace(x.Request.Vin))
            .WithMessage("رقم الهيكل (VIN) يجب أن يكون 17 حرفاً");
    }
}

public sealed class RecordVehicleMileageValidator : AbstractValidator<RecordVehicleMileageCommand>
{
    public RecordVehicleMileageValidator()
    {
        RuleFor(x => x.Request.Mileage)
            .GreaterThanOrEqualTo(0).WithMessage("قراءة العداد غير صالحة");
    }
}

public sealed class RecordOilChangeValidator : AbstractValidator<RecordOilChangeCommand>
{
    public RecordOilChangeValidator()
    {
        RuleFor(x => x.Request.Mileage)
            .GreaterThanOrEqualTo(0).WithMessage("قراءة العداد غير صالحة");
    }
}
