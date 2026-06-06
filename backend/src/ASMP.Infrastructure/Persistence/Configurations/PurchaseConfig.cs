using ASMP.Domain.Purchases;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ASMP.Infrastructure.Persistence.Configurations;

public sealed class SupplierConfig : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> b)
    {
        b.ToTable("suppliers");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.Code).HasMaxLength(30).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(200);
        b.Property(x => x.ContactPerson).HasMaxLength(200);
        b.Property(x => x.Phone).HasMaxLength(30);
        b.Property(x => x.Email).HasMaxLength(200);
        b.Property(x => x.TaxNumber).HasMaxLength(50);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.HasIndex(x => x.IsDeleted);
        b.HasMany(x => x.BranchAccounts).WithOne(x => x.Supplier).HasForeignKey(x => x.SupplierId);
    }
}

public sealed class SupplierBranchAccountConfig : IEntityTypeConfiguration<SupplierBranchAccount>
{
    public void Configure(EntityTypeBuilder<SupplierBranchAccount> b)
    {
        b.ToTable("supplier_branch_accounts");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Balance).HasColumnType("decimal(19,4)");
        b.Property(x => x.CreditLimit).HasColumnType("decimal(19,4)");
        b.HasIndex(x => new { x.SupplierId, x.BranchId }).IsUnique();
    }
}

public sealed class PurchaseInvoiceConfig : IEntityTypeConfiguration<PurchaseInvoice>
{
    public void Configure(EntityTypeBuilder<PurchaseInvoice> b)
    {
        b.ToTable("purchase_invoices");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.InvoiceNumber).HasMaxLength(30).IsRequired();
        b.HasIndex(x => new { x.BranchId, x.InvoiceNumber }).IsUnique();
        b.Property(x => x.SupplierInvoiceNumber).HasMaxLength(50);
        b.Property(x => x.Status).HasConversion<byte>();
        b.Property(x => x.Subtotal).HasColumnType("decimal(19,4)");
        b.Property(x => x.TaxAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.GrandTotal).HasColumnType("decimal(19,4)");
        b.Property(x => x.PaidAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.AttachmentUrl).HasMaxLength(500);
        b.Property(x => x.JournalEntryId).IsRequired(false);
        b.Property(x => x.PurchaseOrderId).IsRequired(false);
        b.Property(x => x.GoodsReceiptId).IsRequired(false);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId);
        b.HasMany(x => x.Lines).WithOne(x => x.Invoice).HasForeignKey(x => x.InvoiceId);
        b.HasIndex(x => new { x.BranchId, x.InvoiceDate, x.Status });
    }
}

public sealed class PurchaseInvoiceLineConfig : IEntityTypeConfiguration<PurchaseInvoiceLine>
{
    public void Configure(EntityTypeBuilder<PurchaseInvoiceLine> b)
    {
        b.ToTable("purchase_invoice_lines");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Quantity).HasColumnType("decimal(19,4)");
        b.Property(x => x.UnitCost).HasColumnType("decimal(19,4)");
        b.Property(x => x.TaxRate).HasColumnType("decimal(5,2)");
        b.Property(x => x.TaxAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.LineTotal).HasColumnType("decimal(19,4)");
        b.Property(x => x.PoLineId).IsRequired(false);
        b.Property(x => x.GrnLineId).IsRequired(false);
        b.HasIndex(x => new { x.InvoiceId, x.LineNumber }).IsUnique();
    }
}

public sealed class PurchaseReturnConfig : IEntityTypeConfiguration<PurchaseReturn>
{
    public void Configure(EntityTypeBuilder<PurchaseReturn> b)
    {
        b.ToTable("purchase_returns");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.ReturnNumber).HasMaxLength(30).IsRequired();
        b.HasIndex(x => new { x.BranchId, x.ReturnNumber }).IsUnique();
        b.Property(x => x.Reason).HasMaxLength(500);
        b.Property(x => x.Subtotal).HasColumnType("decimal(19,4)");
        b.Property(x => x.TaxAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.GrandTotal).HasColumnType("decimal(19,4)");
        b.HasOne(x => x.OriginalInvoice).WithMany().HasForeignKey(x => x.OriginalInvoiceId);
        b.HasMany(x => x.Lines).WithOne(x => x.Return).HasForeignKey(x => x.ReturnId);
    }
}

public sealed class PurchaseReturnLineConfig : IEntityTypeConfiguration<PurchaseReturnLine>
{
    public void Configure(EntityTypeBuilder<PurchaseReturnLine> b)
    {
        b.ToTable("purchase_return_lines");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Quantity).HasColumnType("decimal(19,4)");
        b.Property(x => x.UnitCost).HasColumnType("decimal(19,4)");
        b.Property(x => x.TaxAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.LineTotal).HasColumnType("decimal(19,4)");
        b.HasOne(x => x.OriginalLine).WithMany().HasForeignKey(x => x.OriginalLineId);
    }
}

public sealed class PurchaseOrderConfig : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> b)
    {
        b.ToTable("purchase_orders");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.OrderNumber).HasMaxLength(30).IsRequired();
        b.HasIndex(x => new { x.BranchId, x.OrderNumber }).IsUnique();
        b.Property(x => x.Status).HasConversion<byte>();
        b.Property(x => x.Subtotal).HasColumnType("decimal(19,4)");
        b.Property(x => x.TaxAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.GrandTotal).HasColumnType("decimal(19,4)");
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId);
        b.HasMany(x => x.Lines).WithOne(x => x.Order).HasForeignKey(x => x.OrderId);
        b.HasIndex(x => new { x.BranchId, x.OrderDate, x.Status });
    }
}

public sealed class PurchaseOrderLineConfig : IEntityTypeConfiguration<PurchaseOrderLine>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderLine> b)
    {
        b.ToTable("purchase_order_lines");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Quantity).HasColumnType("decimal(19,4)");
        b.Property(x => x.UnitCost).HasColumnType("decimal(19,4)");
        b.Property(x => x.TaxRate).HasColumnType("decimal(5,2)");
        b.Property(x => x.TaxAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.LineTotal).HasColumnType("decimal(19,4)");
        b.HasIndex(x => new { x.OrderId, x.LineNumber }).IsUnique();
    }
}

public sealed class GoodsReceiptNoteConfig : IEntityTypeConfiguration<GoodsReceiptNote>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptNote> b)
    {
        b.ToTable("goods_receipt_notes");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.GrnNumber).HasMaxLength(30).IsRequired();
        b.HasIndex(x => new { x.BranchId, x.GrnNumber }).IsUnique();
        b.Property(x => x.Status).HasConversion<byte>();
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.HasOne(x => x.PurchaseOrder).WithMany().HasForeignKey(x => x.PurchaseOrderId);
        b.HasMany(x => x.Lines).WithOne(x => x.Grn).HasForeignKey(x => x.GrnId);
    }
}

public sealed class GoodsReceiptLineConfig : IEntityTypeConfiguration<GoodsReceiptLine>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptLine> b)
    {
        b.ToTable("goods_receipt_lines");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Quantity).HasColumnType("decimal(19,4)");
        b.Property(x => x.UnitCost).HasColumnType("decimal(19,4)");
        b.HasOne(x => x.PoLine).WithMany().HasForeignKey(x => x.PoLineId);
    }
}
