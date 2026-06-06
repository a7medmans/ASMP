using ASMP.Domain.Common;

namespace ASMP.Domain.Products;

public sealed class Product : Entity, IAuditable, ISoftDelete
{
    public string Sku { get; private set; } = default!;
    public string? Barcode { get; private set; }
    public string Name { get; private set; } = default!;
    public string? NameAr { get; private set; }
    public int? CategoryId { get; private set; }
    public ProductType ProductType { get; private set; }
    public string UnitOfMeasure { get; private set; } = "PCS";
    public decimal CostPrice { get; private set; }
    public decimal SellPrice { get; private set; }
    public decimal TaxRate { get; private set; } = 15m;
    public decimal MinStockLevel { get; private set; }
    public decimal? MaxStockLevel { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool IsStockTracked { get; private set; } = true;
    public string? Brand { get; private set; }
    public string? Notes { get; private set; }

    public DateTime CreatedAt { get; set; }
    public long? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public long? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public long? DeletedBy { get; set; }

    public Category? Category { get; set; }
    public ICollection<ProductBarcode> Barcodes { get; set; } = [];

    private Product() { }

    public static Result<Product> Create(
        string sku, string name, string? nameAr, int? categoryId,
        ProductType productType, string unitOfMeasure,
        decimal costPrice, decimal sellPrice, decimal taxRate,
        decimal minStockLevel, decimal? maxStockLevel,
        string? barcode, string? brand, string? notes, bool isStockTracked = true)
    {
        if (string.IsNullOrWhiteSpace(sku))
            return Error.Validation("Product.SkuRequired", "رمز SKU مطلوب");
        if (string.IsNullOrWhiteSpace(name))
            return Error.Validation("Product.NameRequired", "اسم المنتج مطلوب");
        if (costPrice < 0 || sellPrice < 0)
            return Error.Validation("Product.InvalidPrice", "الأسعار لا يمكن أن تكون سالبة");
        if (minStockLevel < 0)
            return Error.Validation("Product.InvalidMinStock", "الحد الأدنى للمخزون لا يمكن أن يكون سالباً");

        return new Product
        {
            Sku = sku.Trim().ToUpperInvariant(),
            Barcode = barcode?.Trim(),
            Name = name.Trim(),
            NameAr = nameAr?.Trim(),
            CategoryId = categoryId,
            ProductType = productType,
            UnitOfMeasure = string.IsNullOrWhiteSpace(unitOfMeasure) ? "PCS" : unitOfMeasure.Trim(),
            CostPrice = costPrice,
            SellPrice = sellPrice,
            TaxRate = taxRate,
            MinStockLevel = minStockLevel,
            MaxStockLevel = maxStockLevel,
            Brand = brand?.Trim(),
            Notes = notes?.Trim(),
            IsStockTracked = isStockTracked,
        };
    }

    public Result Update(
        string name, string? nameAr, int? categoryId,
        ProductType productType, string unitOfMeasure,
        decimal costPrice, decimal sellPrice, decimal taxRate,
        decimal minStockLevel, decimal? maxStockLevel,
        string? barcode, string? brand, string? notes,
        bool isActive, bool isStockTracked)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Error.Validation("Product.NameRequired", "اسم المنتج مطلوب");

        Name = name.Trim();
        NameAr = nameAr?.Trim();
        CategoryId = categoryId;
        ProductType = productType;
        UnitOfMeasure = unitOfMeasure.Trim();
        CostPrice = costPrice;
        SellPrice = sellPrice;
        TaxRate = taxRate;
        MinStockLevel = minStockLevel;
        MaxStockLevel = maxStockLevel;
        Barcode = barcode?.Trim();
        Brand = brand?.Trim();
        Notes = notes?.Trim();
        IsActive = isActive;
        IsStockTracked = isStockTracked;
        return Result.Success();
    }

    public void SoftDelete(long? userId)
    {
        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        DeletedBy = userId;
    }
}
