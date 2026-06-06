using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Modules.Products.Dtos;
using ASMP.Application.Modules.Products.Mappings;
using ASMP.Application.Modules.Products;
using ASMP.Domain.Common;
using ASMP.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Products.Commands;

public sealed record CreateCategoryCommand(CreateCategoryRequest Request) : ICommand<Result<CategoryDto>>;

internal sealed class CreateCategoryCommandHandler(IInventoryDataAccess data)
    : ICommandHandler<CreateCategoryCommand, Result<CategoryDto>>
{
    public async Task<Result<CategoryDto>> HandleAsync(CreateCategoryCommand command, CancellationToken ct)
    {
        var req = command.Request;
        if (await data.CategoryCodeExistsAsync(req.Code.Trim(), null, ct))
            return Error.Conflict("Category.DuplicateCode", "رمز الفئة مستخدم مسبقاً");

        var cat = Category.Create(req.Code, req.Name, req.NameAr, req.ParentId, req.SortOrder);
        await data.AddCategoryAsync(cat, ct);
        return ProductMapper.ToCategory(cat);
    }
}

public sealed record CreateBrandCommand(CreateBrandRequest Request) : ICommand<Result<BrandDto>>;

internal sealed class CreateBrandCommandHandler(IInventoryDataAccess data)
    : ICommandHandler<CreateBrandCommand, Result<BrandDto>>
{
    public async Task<Result<BrandDto>> HandleAsync(CreateBrandCommand command, CancellationToken ct)
    {
        var name = command.Request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return Error.Validation("Brand.NameRequired", "اسم العلامة التجارية مطلوب");

        if (await data.BrandNameExistsAsync(name, null, ct))
            return Error.Conflict("Brand.Duplicate", "العلامة التجارية موجودة مسبقاً");

        var existing = await data.GetBrandByNameAsync(name, ct);
        if (existing is not null)
            return ProductMapper.ToBrand(existing);

        var code = BrandCodeHelper.FromName(name);
        var nameAr = ProductBrandCatalog.SanitizeNameAr(command.Request.NameAr?.Trim());
        var brand = ProductBrand.Create(code, name, nameAr);
        await data.AddBrandAsync(brand, ct);
        return ProductMapper.ToBrand(brand);
    }
}

internal static class BrandCodeHelper
{
    public static string FromName(string name)
    {
        var chars = name.ToUpperInvariant().Where(c => char.IsLetterOrDigit(c)).ToArray();
        var slug = new string(chars);
        if (slug.Length > 24) slug = slug[..24];
        if (slug.Length >= 2) return slug;
        return $"BR{DateTime.UtcNow.Ticks % 100000:D5}";
    }
}

internal static class ProductBrandEnsurer
{
    public static async Task EnsureAsync(IInventoryDataAccess data, string? brand, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(brand)) return;
        if (await data.BrandNameExistsAsync(brand, null, ct)) return;
        var entity = ProductBrand.Create(BrandCodeHelper.FromName(brand), brand.Trim(), null);
        await data.AddBrandAsync(entity, ct);
    }
}

public sealed record UpdateCategoryCommand(int Id, UpdateCategoryRequest Request) : ICommand<Result<CategoryDto>>;

internal sealed class UpdateCategoryCommandHandler(IInventoryDataAccess data, IUnitOfWork uow)
    : ICommandHandler<UpdateCategoryCommand, Result<CategoryDto>>
{
    public async Task<Result<CategoryDto>> HandleAsync(UpdateCategoryCommand command, CancellationToken ct)
    {
        var cat = await data.GetCategoryAsync(command.Id, ct);
        if (cat is null) return Error.NotFound("Category.NotFound", "الفئة غير موجودة");

        cat.Name = command.Request.Name.Trim();
        cat.NameAr = command.Request.NameAr?.Trim();
        cat.ParentId = command.Request.ParentId;
        cat.IsActive = command.Request.IsActive;
        cat.SortOrder = command.Request.SortOrder;
        data.UpdateCategory(cat);
        await uow.SaveChangesAsync(ct);
        return ProductMapper.ToCategory(cat);
    }
}

public sealed record CreateProductCommand(CreateProductRequest Request, long? UserId)
    : ICommand<Result<ProductDetailDto>>;

internal sealed class CreateProductCommandHandler(IUnitOfWork uow, IInventoryDataAccess data)
    : ICommandHandler<CreateProductCommand, Result<ProductDetailDto>>
{
    public async Task<Result<ProductDetailDto>> HandleAsync(CreateProductCommand command, CancellationToken ct)
    {
        var req = command.Request;
        await ProductBrandEnsurer.EnsureAsync(data, req.Brand, ct);
        var dup = await uow.Repository<Product>().QueryNoTracking()
            .AnyAsync(p => p.Sku == req.Sku.Trim().ToUpperInvariant(), ct);
        if (dup) return Error.Conflict("Product.DuplicateSku", "رمز SKU مستخدم مسبقاً");

        var result = Product.Create(
            req.Sku, req.Name, req.NameAr, req.CategoryId, req.ProductType, req.UnitOfMeasure,
            req.CostPrice, req.SellPrice, req.TaxRate, req.MinStockLevel, req.MaxStockLevel,
            req.Barcode, req.Brand, req.Notes, req.IsStockTracked);
        if (result.IsFailure) return result.Error;

        var product = result.Value!;
        product.CreatedBy = command.UserId;
        await uow.Repository<Product>().AddAsync(product, ct);
        await uow.SaveChangesAsync(ct);

        if (!string.IsNullOrWhiteSpace(req.Barcode))
        {
            await uow.Repository<ProductBarcode>().AddAsync(
                ProductBarcode.Create(product.Id, req.Barcode!, BarcodeType.Ean13, true), ct);
            await uow.SaveChangesAsync(ct);
        }

        return ProductMapper.ToDetail(product, null);
    }
}

public sealed record UpdateProductCommand(long Id, UpdateProductRequest Request, long? UserId)
    : ICommand<Result<ProductDetailDto>>;

internal sealed class UpdateProductCommandHandler(IUnitOfWork uow, IInventoryDataAccess data)
    : ICommandHandler<UpdateProductCommand, Result<ProductDetailDto>>
{
    public async Task<Result<ProductDetailDto>> HandleAsync(UpdateProductCommand command, CancellationToken ct)
    {
        var product = await uow.Repository<Product>().Query()
            .Include(p => p.Barcodes)
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == command.Id, ct);
        if (product is null) return Error.NotFound("Product.NotFound", "المنتج غير موجود");

        var req = command.Request;
        await ProductBrandEnsurer.EnsureAsync(data, req.Brand, ct);
        var update = product.Update(
            req.Name, req.NameAr, req.CategoryId, req.ProductType, req.UnitOfMeasure,
            req.CostPrice, req.SellPrice, req.TaxRate, req.MinStockLevel, req.MaxStockLevel,
            req.Barcode, req.Brand, req.Notes, req.IsActive, req.IsStockTracked);
        if (update.IsFailure) return update.Error;

        product.UpdatedBy = command.UserId;
        uow.Repository<Product>().Update(product);
        await uow.SaveChangesAsync(ct);
        return ProductMapper.ToDetail(product, product.Category?.Name);
    }
}

public sealed record DeleteProductCommand(long Id, long? UserId) : ICommand<Result>;

internal sealed class DeleteProductCommandHandler(IUnitOfWork uow)
    : ICommandHandler<DeleteProductCommand, Result>
{
    public async Task<Result> HandleAsync(DeleteProductCommand command, CancellationToken ct)
    {
        var product = await uow.Repository<Product>().GetByIdAsync(command.Id, ct);
        if (product is null) return Error.NotFound("Product.NotFound", "المنتج غير موجود");
        product.SoftDelete(command.UserId);
        uow.Repository<Product>().Update(product);
        await uow.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed record AddProductBarcodeCommand(long ProductId, AddBarcodeRequest Request) : ICommand<Result<ProductBarcodeDto>>;

internal sealed class AddProductBarcodeCommandHandler(IUnitOfWork uow)
    : ICommandHandler<AddProductBarcodeCommand, Result<ProductBarcodeDto>>
{
    public async Task<Result<ProductBarcodeDto>> HandleAsync(AddProductBarcodeCommand command, CancellationToken ct)
    {
        var product = await uow.Repository<Product>().GetByIdAsync(command.ProductId, ct);
        if (product is null) return Error.NotFound("Product.NotFound", "المنتج غير موجود");

        var dup = await uow.Repository<ProductBarcode>().QueryNoTracking()
            .AnyAsync(b => b.Barcode == command.Request.Barcode.Trim(), ct);
        if (dup) return Error.Conflict("Barcode.Duplicate", "الباركود مستخدم مسبقاً");

        var bc = ProductBarcode.Create(command.ProductId, command.Request.Barcode, command.Request.BarcodeType, command.Request.IsPrimary);
        await uow.Repository<ProductBarcode>().AddAsync(bc, ct);
        await uow.SaveChangesAsync(ct);
        return new ProductBarcodeDto(bc.Id, bc.Barcode, bc.BarcodeType, bc.IsPrimary);
    }
}
