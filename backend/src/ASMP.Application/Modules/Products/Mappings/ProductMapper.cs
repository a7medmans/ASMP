using ASMP.Application.Modules.Products.Dtos;
using ASMP.Domain.Products;

namespace ASMP.Application.Modules.Products.Mappings;

internal static class ProductMapper
{
    public static ProductDetailDto ToDetail(Product p, string? categoryName) => new(
        p.Id, p.PublicId, p.Sku, p.Barcode, p.Name, p.NameAr,
        p.CategoryId, categoryName, p.ProductType, p.UnitOfMeasure,
        p.CostPrice, p.SellPrice, p.TaxRate, p.MinStockLevel, p.MaxStockLevel,
        p.IsActive, p.IsStockTracked, p.Brand, p.Notes,
        p.Barcodes.Select(b => new ProductBarcodeDto(b.Id, b.Barcode, b.BarcodeType, b.IsPrimary)).ToList(),
        p.CreatedAt, p.UpdatedAt);

    public static CategoryDto ToCategory(Category c) =>
        new(c.Id, c.Code, c.Name, c.NameAr, c.ParentId, c.IsActive, c.SortOrder);

    public static BrandDto ToBrand(ProductBrand b) =>
        new(b.Id, b.Code, b.Name, b.NameAr, b.IsActive, b.SortOrder);
}
