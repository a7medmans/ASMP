using ASMP.Domain.Customers;
using ASMP.Domain.Sales;
using ASMP.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ASMP.Infrastructure.Persistence.Configurations;

public sealed class SalesInvoiceConfig : IEntityTypeConfiguration<SalesInvoice>
{
    public void Configure(EntityTypeBuilder<SalesInvoice> b)
    {
        b.ToTable("sales_invoices");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.InvoiceNumber).HasMaxLength(30).IsRequired();
        b.HasIndex(x => new { x.BranchId, x.InvoiceNumber }).IsUnique();
        b.Property(x => x.InvoiceType).HasConversion<byte>();
        b.Property(x => x.Status).HasConversion<byte>();
        b.Property(x => x.PaymentStatus).HasConversion<byte>();
        b.Property(x => x.Subtotal).HasColumnType("decimal(19,4)");
        b.Property(x => x.DiscountAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.TaxAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.GrandTotal).HasColumnType("decimal(19,4)");
        b.Property(x => x.PaidAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.Property(x => x.JournalEntryId).IsRequired(false);
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.SetNull);
        b.Property(x => x.ServiceOrderId).IsRequired(false);
        b.HasMany(x => x.Lines).WithOne(x => x.Invoice).HasForeignKey(x => x.InvoiceId);
        b.HasIndex(x => new { x.BranchId, x.InvoiceDate, x.Status });
    }
}

public sealed class SalesInvoiceLineConfig : IEntityTypeConfiguration<SalesInvoiceLine>
{
    public void Configure(EntityTypeBuilder<SalesInvoiceLine> b)
    {
        b.ToTable("sales_invoice_lines");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.Property(x => x.Quantity).HasColumnType("decimal(19,4)");
        b.Property(x => x.UnitPrice).HasColumnType("decimal(19,4)");
        b.Property(x => x.DiscountAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.TaxRate).HasColumnType("decimal(5,2)");
        b.Property(x => x.TaxAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.LineTotal).HasColumnType("decimal(19,4)");
        b.Property(x => x.CostAmount).HasColumnType("decimal(19,4)");
        b.HasIndex(x => new { x.InvoiceId, x.LineNumber }).IsUnique();
    }
}

public sealed class BnplSettlementConfig : IEntityTypeConfiguration<BnplSettlement>
{
    public void Configure(EntityTypeBuilder<BnplSettlement> b)
    {
        b.ToTable("bnpl_settlements");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.SettlementNumber).HasMaxLength(30).IsRequired();
        b.HasIndex(x => new { x.BranchId, x.SettlementNumber }).IsUnique();
        b.Property(x => x.PlatformReference).HasMaxLength(100).IsRequired();
        b.Property(x => x.Amount).HasColumnType("decimal(19,4)");
        b.Property(x => x.Status).HasConversion<byte>();
        b.Property(x => x.BankReference).HasMaxLength(100);
        b.HasOne(x => x.Payment).WithMany().HasForeignKey(x => x.PaymentId);
        b.HasOne(x => x.PaymentMethod).WithMany().HasForeignKey(x => x.PaymentMethodId);
        b.HasOne(x => x.SalesInvoice).WithMany().HasForeignKey(x => x.SalesInvoiceId);
        b.HasIndex(x => new { x.BranchId, x.Status, x.ExpectedSettlementDate });
    }
}

public sealed class PaymentMethodConfig : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> b)
    {
        b.ToTable("payment_methods");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(30).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(100);
    }
}

public sealed class PaymentConfig : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        b.ToTable("payments");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.PaymentNumber).HasMaxLength(30).IsRequired();
        b.HasIndex(x => new { x.BranchId, x.PaymentNumber }).IsUnique();
        b.Property(x => x.PaymentType).HasConversion<byte>();
        b.Property(x => x.Status).HasConversion<byte>();
        b.Property(x => x.Amount).HasColumnType("decimal(19,4)");
        b.Property(x => x.ReferenceNumber).HasMaxLength(100);
        b.Property(x => x.Notes).HasMaxLength(500);
        b.Property(x => x.JournalEntryId).IsRequired(false);
        b.Property(x => x.SupplierId).IsRequired(false);
        b.HasOne(x => x.PaymentMethod).WithMany().HasForeignKey(x => x.PaymentMethodId);
        b.HasOne<ASMP.Domain.Purchases.Supplier>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.SetNull);
        b.HasMany(x => x.Allocations).WithOne(x => x.Payment).HasForeignKey(x => x.PaymentId);
    }
}

public sealed class PaymentAllocationConfig : IEntityTypeConfiguration<PaymentAllocation>
{
    public void Configure(EntityTypeBuilder<PaymentAllocation> b)
    {
        b.ToTable("payment_allocations");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.DocumentType).HasMaxLength(50).IsRequired();
        b.Property(x => x.AllocatedAmount).HasColumnType("decimal(19,4)");
    }
}

public sealed class SalesReturnConfig : IEntityTypeConfiguration<SalesReturn>
{
    public void Configure(EntityTypeBuilder<SalesReturn> b)
    {
        b.ToTable("sales_returns");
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
        b.Property(x => x.Status).HasConversion<byte>();
        b.HasOne(x => x.OriginalInvoice).WithMany().HasForeignKey(x => x.OriginalInvoiceId);
        b.HasMany(x => x.Lines).WithOne(x => x.Return).HasForeignKey(x => x.ReturnId);
    }
}

public sealed class SalesReturnLineConfig : IEntityTypeConfiguration<SalesReturnLine>
{
    public void Configure(EntityTypeBuilder<SalesReturnLine> b)
    {
        b.ToTable("sales_return_lines");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Quantity).HasColumnType("decimal(19,4)");
        b.Property(x => x.UnitPrice).HasColumnType("decimal(19,4)");
        b.Property(x => x.TaxAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.LineTotal).HasColumnType("decimal(19,4)");
        b.HasOne(x => x.OriginalLine).WithMany().HasForeignKey(x => x.OriginalLineId);
    }
}
