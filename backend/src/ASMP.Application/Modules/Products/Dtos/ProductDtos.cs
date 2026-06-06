using ASMP.Domain.Products;

namespace ASMP.Application.Modules.Products.Dtos;

public sealed record CategoryDto(int Id, string Code, string Name, string? NameAr, int? ParentId, bool IsActive, int SortOrder);

public sealed record BrandDto(int Id, string Code, string Name, string? NameAr, bool IsActive, int SortOrder);

public sealed record CreateBrandRequest(string Name, string? NameAr);

public sealed record ProductListItemDto(
    long Id,
    Guid PublicId,
    string Sku,
    string? Barcode,
    string Name,
    string? NameAr,
    int? CategoryId,
    string? CategoryName,
    string? Brand,
    ProductType ProductType,
    decimal SellPrice,
    decimal MinStockLevel,
    bool IsActive,
    bool IsStockTracked,
    decimal? QuantityOnHand,
    bool IsBelowMin);

public sealed record ProductDetailDto(
    long Id,
    Guid PublicId,
    string Sku,
    string? Barcode,
    string Name,
    string? NameAr,
    int? CategoryId,
    string? CategoryName,
    ProductType ProductType,
    string UnitOfMeasure,
    decimal CostPrice,
    decimal SellPrice,
    decimal TaxRate,
    decimal MinStockLevel,
    decimal? MaxStockLevel,
    bool IsActive,
    bool IsStockTracked,
    string? Brand,
    string? Notes,
    IReadOnlyList<ProductBarcodeDto> Barcodes,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record ProductBarcodeDto(long Id, string Barcode, BarcodeType BarcodeType, bool IsPrimary);

public sealed record ProductLookupItemDto(
    long Id,
    string Sku,
    string? Barcode,
    string Name,
    string? NameAr,
    decimal SellPrice,
    decimal? QuantityOnHand);

public sealed record CreateCategoryRequest(string Code, string Name, string? NameAr, int? ParentId, int SortOrder = 0);

public sealed record UpdateCategoryRequest(string Name, string? NameAr, int? ParentId, bool IsActive, int SortOrder);

public sealed record CreateProductRequest(
    string Sku,
    string Name,
    string? NameAr,
    int? CategoryId,
    ProductType ProductType,
    string UnitOfMeasure,
    decimal CostPrice,
    decimal SellPrice,
    decimal TaxRate,
    decimal MinStockLevel,
    decimal? MaxStockLevel,
    string? Barcode,
    string? Brand,
    string? Notes,
    bool IsStockTracked = true);

public sealed record UpdateProductRequest(
    string Name,
    string? NameAr,
    int? CategoryId,
    ProductType ProductType,
    string UnitOfMeasure,
    decimal CostPrice,
    decimal SellPrice,
    decimal TaxRate,
    decimal MinStockLevel,
    decimal? MaxStockLevel,
    string? Barcode,
    string? Brand,
    string? Notes,
    bool IsActive,
    bool IsStockTracked);

public sealed record AddBarcodeRequest(string Barcode, BarcodeType BarcodeType, bool IsPrimary);

public sealed record InventoryStatsDto(
    int TotalProducts,
    int ActiveProducts,
    int LowStockCount,
    decimal TotalStockValue);
