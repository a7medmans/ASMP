using ASMP.Application.Modules.Customers.Commands;
using ASMP.Application.Modules.Customers.Dtos;
using FluentValidation;

namespace ASMP.Application.Modules.Customers.Validators;

public sealed class CreateCustomerValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerValidator()
    {
        RuleFor(x => x.Request.DisplayName)
            .NotEmpty().WithMessage("اسم العميل مطلوب")
            .MaximumLength(200);

        RuleFor(x => x.Request.CreditLimit)
            .GreaterThanOrEqualTo(0).WithMessage("الحد الائتماني لا يمكن أن يكون سالباً");

        RuleFor(x => x.Request.Email)
            .EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Request.Email))
            .WithMessage("البريد الإلكتروني غير صالح");

        RuleFor(x => x.Request.Phone)
            .NotEmpty().WithMessage("رقم الجوال مطلوب");

        RuleFor(x => x.Request.Phone)
            .Must(BeValidPhone!)
            .WithMessage("رقم الجوال غير صالح (مثال: 05XXXXXXXX)");
    }

    private static bool BeValidPhone(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        return digits.Length >= 9 && digits.Length <= 15;
    }
}

public sealed class UpdateCustomerValidator : AbstractValidator<UpdateCustomerCommand>
{
    public UpdateCustomerValidator()
    {
        RuleFor(x => x.Request.DisplayName)
            .NotEmpty().WithMessage("اسم العميل مطلوب")
            .MaximumLength(200);

        RuleFor(x => x.Request.CreditLimit)
            .GreaterThanOrEqualTo(0).WithMessage("الحد الائتماني لا يمكن أن يكون سالباً");

        RuleFor(x => x.Request.Email)
            .EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Request.Email))
            .WithMessage("البريد الإلكتروني غير صالح");

        RuleFor(x => x.Request.Phone)
            .Must(BeValidPhone).When(x => !string.IsNullOrWhiteSpace(x.Request.Phone))
            .WithMessage("رقم الجوال غير صالح (مثال: 05XXXXXXXX)");
    }

    private static bool BeValidPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return true;
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        return digits.Length >= 9 && digits.Length <= 15;
    }
}

public sealed class AddCustomerNoteValidator : AbstractValidator<AddCustomerNoteCommand>
{
    public AddCustomerNoteValidator()
    {
        RuleFor(x => x.Request.Content)
            .NotEmpty().WithMessage("محتوى الملاحظة مطلوب")
            .MaximumLength(4000);
    }
}

public sealed class UpdateCustomerNoteValidator : AbstractValidator<UpdateCustomerNoteCommand>
{
    public UpdateCustomerNoteValidator()
    {
        RuleFor(x => x.Request.Content)
            .NotEmpty().WithMessage("محتوى الملاحظة مطلوب")
            .MaximumLength(4000);
    }
}
