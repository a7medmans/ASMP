using ASMP.Domain.Inventory;
using ASMP.Domain.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ASMP.Infrastructure.Persistence.Configurations;

public sealed class CategoryConfig : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.ToTable("categories");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(200);
        b.HasIndex(x => x.Code).IsUnique();
        b.HasOne(x => x.Parent).WithMany(x => x.Children).HasForeignKey(x => x.ParentId);
    }
}

public sealed class ProductConfig : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.ToTable("products");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.Sku).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.Sku).IsUnique();
        b.Property(x => x.Barcode).HasMaxLength(50);
        b.Property(x => x.Name).HasMaxLength(300).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(300);
        b.Property(x => x.ProductType).HasConversion<byte>();
        b.Property(x => x.UnitOfMeasure).HasMaxLength(20).IsRequired();
        b.Property(x => x.CostPrice).HasColumnType("decimal(19,4)");
        b.Property(x => x.SellPrice).HasColumnType("decimal(19,4)");
        b.Property(x => x.TaxRate).HasColumnType("decimal(5,2)");
        b.Property(x => x.MinStockLevel).HasColumnType("decimal(19,4)");
        b.Property(x => x.MaxStockLevel).HasColumnType("decimal(19,4)");
        b.Property(x => x.Brand).HasMaxLength(100);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
        b.HasIndex(x => x.Name);
        b.HasIndex(x => x.Barcode);
        b.HasIndex(x => x.IsDeleted);
    }
}

public sealed class ProductBarcodeConfig : IEntityTypeConfiguration<ProductBarcode>
{
    public void Configure(EntityTypeBuilder<ProductBarcode> b)
    {
        b.ToTable("product_barcodes");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Barcode).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.Barcode).IsUnique();
        b.Property(x => x.BarcodeType).HasConversion<byte>();
        b.HasOne(x => x.Product).WithMany(p => p.Barcodes).HasForeignKey(x => x.ProductId);
    }
}

public sealed class InventoryLedgerConfig : IEntityTypeConfiguration<InventoryLedgerEntry>
{
    public void Configure(EntityTypeBuilder<InventoryLedgerEntry> b)
    {
        b.ToTable("inventory_ledger");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.TransactionType).HasConversion<byte>();
        b.Property(x => x.ReferenceType).HasMaxLength(50).IsRequired();
        b.Property(x => x.QuantityDelta).HasColumnType("decimal(19,4)");
        b.Property(x => x.UnitCost).HasColumnType("decimal(19,4)");
        b.Property(x => x.TotalCost).HasColumnType("decimal(19,4)");
        b.Property(x => x.QuantityAfter).HasColumnType("decimal(19,4)");
        b.Property(x => x.WacAfter).HasColumnType("decimal(19,4)");
        b.Property(x => x.Notes).HasMaxLength(500);
        b.Property(x => x.IdempotencyKey).HasMaxLength(100);
        b.HasIndex(x => x.IdempotencyKey).IsUnique();
        b.HasIndex(x => new { x.BranchId, x.ProductId, x.OccurredAt });
        b.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
    }
}

public sealed class InventoryStockConfig : IEntityTypeConfiguration<InventoryStock>
{
    public void Configure(EntityTypeBuilder<InventoryStock> b)
    {
        b.ToTable("inventory_stock");
        b.HasKey(x => new { x.BranchId, x.ProductId });
        b.Property(x => x.QuantityOnHand).HasColumnType("decimal(19,4)");
        b.Property(x => x.WeightedAvgCost).HasColumnType("decimal(19,4)");
        b.Property(x => x.ReservedQuantity).HasColumnType("decimal(19,4)");
        b.Ignore(x => x.AvailableQuantity);
        b.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
    }
}

public sealed class StockAdjustmentConfig : IEntityTypeConfiguration<StockAdjustment>
{
    public void Configure(EntityTypeBuilder<StockAdjustment> b)
    {
        b.ToTable("stock_adjustments");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.AdjustmentNumber).HasMaxLength(30).IsRequired();
        b.HasIndex(x => new { x.BranchId, x.AdjustmentNumber }).IsUnique();
        b.Property(x => x.Reason).HasConversion<byte>();
        b.Property(x => x.Status).HasConversion<byte>();
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.HasMany(x => x.Lines).WithOne(x => x.Adjustment).HasForeignKey(x => x.AdjustmentId);
    }
}

public sealed class StockAdjustmentLineConfig : IEntityTypeConfiguration<StockAdjustmentLine>
{
    public void Configure(EntityTypeBuilder<StockAdjustmentLine> b)
    {
        b.ToTable("stock_adjustment_lines");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.SystemQuantity).HasColumnType("decimal(19,4)");
        b.Property(x => x.CountedQuantity).HasColumnType("decimal(19,4)");
        b.Property(x => x.UnitCost).HasColumnType("decimal(19,4)");
        b.Ignore(x => x.QuantityDelta);
    }
}
