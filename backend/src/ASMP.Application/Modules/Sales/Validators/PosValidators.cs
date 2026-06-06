using ASMP.Application.Modules.Sales.Commands;
using FluentValidation;

namespace ASMP.Application.Modules.Sales.Validators;

public sealed class PosCheckoutValidator : AbstractValidator<PosCheckoutCommand>
{
    public PosCheckoutValidator()
    {
        RuleFor(x => x.Request.Lines).NotEmpty();
        RuleForEach(x => x.Request.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Description).NotEmpty().MaximumLength(500);
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.DiscountAmount).GreaterThanOrEqualTo(0);
        });
        RuleFor(x => x.Request.Payments).NotEmpty();
        RuleForEach(x => x.Request.Payments).ChildRules(p =>
        {
            p.RuleFor(x => x.Amount).GreaterThan(0);
            p.RuleFor(x => x.PaymentMethodId).GreaterThan((byte)0);
        });
    }
}

public sealed class SavePosHoldValidator : AbstractValidator<SavePosHoldCommand>
{
    public SavePosHoldValidator()
    {
        RuleFor(x => x.Request.Lines).NotEmpty();
        RuleForEach(x => x.Request.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Description).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
        });
    }
}
