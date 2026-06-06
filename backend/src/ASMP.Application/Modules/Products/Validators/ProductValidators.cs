using ASMP.Application.Modules.Inventory.Commands;
using ASMP.Application.Modules.Products.Commands;
using FluentValidation;

namespace ASMP.Application.Modules.Products.Validators;

public sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.Request.Sku).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Request.Name).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Request.CostPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Request.SellPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Request.MinStockLevel).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateCategoryValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryValidator()
    {
        RuleFor(x => x.Request.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Request.Name).NotEmpty().MaximumLength(200);
    }
}

public sealed class PostPurchaseReceiptValidator : AbstractValidator<PostPurchaseReceiptCommand>
{
    public PostPurchaseReceiptValidator()
    {
        RuleFor(x => x.Request.Quantity).GreaterThan(0);
        RuleFor(x => x.Request.UnitCost).GreaterThanOrEqualTo(0);
        RuleFor(x => x.UserId).GreaterThan(0);
    }
}

public sealed class PostSaleIssueValidator : AbstractValidator<PostSaleIssueCommand>
{
    public PostSaleIssueValidator()
    {
        RuleFor(x => x.Request.Quantity).GreaterThan(0);
        RuleFor(x => x.UserId).GreaterThan(0);
    }
}
