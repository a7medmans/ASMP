using ASMP.Application.Modules.Sales.Commands;
using FluentValidation;

namespace ASMP.Application.Modules.Sales.Validators;

public sealed class CreateSalesReturnValidator : AbstractValidator<CreateSalesReturnCommand>
{
    public CreateSalesReturnValidator()
    {
        RuleFor(x => x.Request.InvoiceId).GreaterThan(0);
        RuleFor(x => x.Request.Lines).NotEmpty();
        RuleForEach(x => x.Request.Lines).ChildRules(l =>
        {
            l.RuleFor(x => x.OriginalLineId).GreaterThan(0);
            l.RuleFor(x => x.Quantity).GreaterThan(0);
        });
    }
}

public sealed class RecordInvoicePaymentValidator : AbstractValidator<RecordInvoicePaymentCommand>
{
    public RecordInvoicePaymentValidator()
    {
        RuleFor(x => x.InvoiceId).GreaterThan(0);
        RuleFor(x => x.Request.Amount).GreaterThan(0);
        RuleFor(x => x.Request.PaymentMethodId).GreaterThan((byte)0);
    }
}
