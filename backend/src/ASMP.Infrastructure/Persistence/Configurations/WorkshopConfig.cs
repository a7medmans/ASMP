using ASMP.Domain.Customers;
using ASMP.Domain.Products;
using ASMP.Domain.Vehicles;
using ASMP.Domain.Workshop;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ASMP.Infrastructure.Persistence.Configurations;

public sealed class WorkshopBayConfig : IEntityTypeConfiguration<WorkshopBay>
{
    public void Configure(EntityTypeBuilder<WorkshopBay> b)
    {
        b.ToTable("bays");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.BayType).HasConversion<byte>();
        b.HasIndex(x => new { x.BranchId, x.BayNumber }).IsUnique();
    }
}

public sealed class WorkshopServiceCatalogConfig : IEntityTypeConfiguration<WorkshopServiceCatalog>
{
    public void Configure(EntityTypeBuilder<WorkshopServiceCatalog> b)
    {
        b.ToTable("workshop_services");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(200);
        b.Property(x => x.DefaultHours).HasColumnType("decimal(19,4)");
        b.Property(x => x.DefaultPrice).HasColumnType("decimal(19,4)");
        b.Property(x => x.TaxRate).HasColumnType("decimal(5,2)");
    }
}

public sealed class VisitConfig : IEntityTypeConfiguration<Visit>
{
    public void Configure(EntityTypeBuilder<Visit> b)
    {
        b.ToTable("visits");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.VisitNumber).HasMaxLength(30).IsRequired();
        b.HasIndex(x => new { x.BranchId, x.VisitNumber }).IsUnique();
        b.Property(x => x.CustomerComplaint).HasMaxLength(2000);
        b.Property(x => x.Status).HasConversion<byte>();
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
        b.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId);
        b.HasMany(x => x.ServiceOrders).WithOne(x => x.Visit).HasForeignKey(x => x.VisitId);
    }
}

public sealed class ServiceOrderConfig : IEntityTypeConfiguration<ServiceOrder>
{
    public void Configure(EntityTypeBuilder<ServiceOrder> b)
    {
        b.ToTable("service_orders");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.OrderNumber).HasMaxLength(30).IsRequired();
        b.HasIndex(x => new { x.BranchId, x.OrderNumber }).IsUnique();
        b.Property(x => x.Status).HasConversion<byte>();
        b.Property(x => x.Priority).HasConversion<byte>();
        b.Property(x => x.LaborTotal).HasColumnType("decimal(19,4)");
        b.Property(x => x.PartsTotal).HasColumnType("decimal(19,4)");
        b.Property(x => x.DiscountAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.TaxAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.GrandTotal).HasColumnType("decimal(19,4)");
        b.Property(x => x.CustomerApprovalToken).HasMaxLength(100);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasOne(x => x.Visit).WithMany(v => v.ServiceOrders).HasForeignKey(x => x.VisitId);
        b.HasOne(x => x.Bay).WithMany().HasForeignKey(x => x.BayId).OnDelete(DeleteBehavior.SetNull);
        b.HasMany(x => x.Lines).WithOne(l => l.ServiceOrder).HasForeignKey(l => l.ServiceOrderId);
        b.HasMany(x => x.StatusHistory).WithOne(h => h.ServiceOrder).HasForeignKey(h => h.ServiceOrderId);
        b.HasMany(x => x.LaborEntries).WithOne(t => t.ServiceOrder).HasForeignKey(t => t.ServiceOrderId);
    }
}

public sealed class ServiceOrderLineConfig : IEntityTypeConfiguration<ServiceOrderLine>
{
    public void Configure(EntityTypeBuilder<ServiceOrderLine> b)
    {
        b.ToTable("service_order_lines");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.LineType).HasConversion<byte>();
        b.Property(x => x.ServiceCode).HasMaxLength(50);
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.Property(x => x.Quantity).HasColumnType("decimal(19,4)");
        b.Property(x => x.UnitPrice).HasColumnType("decimal(19,4)");
        b.Property(x => x.DiscountAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.TaxRate).HasColumnType("decimal(5,2)");
        b.Property(x => x.TaxAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.LineTotal).HasColumnType("decimal(19,4)");
        b.Property(x => x.Status).HasConversion<byte>();
        b.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class ServiceOrderStatusHistoryConfig : IEntityTypeConfiguration<ServiceOrderStatusHistory>
{
    public void Configure(EntityTypeBuilder<ServiceOrderStatusHistory> b)
    {
        b.ToTable("service_order_status_history");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.FromStatus).HasConversion<byte>();
        b.Property(x => x.ToStatus).HasConversion<byte>();
        b.Property(x => x.Notes).HasMaxLength(500);
    }
}

public sealed class LaborTimesheetConfig : IEntityTypeConfiguration<LaborTimesheet>
{
    public void Configure(EntityTypeBuilder<LaborTimesheet> b)
    {
        b.ToTable("labor_timesheets");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.HourlyRate).HasColumnType("decimal(19,4)");
        b.Property(x => x.Notes).HasMaxLength(500);
    }
}

public sealed class InspectionTemplateConfig : IEntityTypeConfiguration<InspectionTemplate>
{
    public void Configure(EntityTypeBuilder<InspectionTemplate> b)
    {
        b.ToTable("inspection_templates");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(200);
        b.HasMany(x => x.Items).WithOne(i => i.Template).HasForeignKey(i => i.TemplateId);
    }
}

public sealed class InspectionTemplateItemConfig : IEntityTypeConfiguration<InspectionTemplateItem>
{
    public void Configure(EntityTypeBuilder<InspectionTemplateItem> b)
    {
        b.ToTable("inspection_template_items");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Category).HasMaxLength(100).IsRequired();
        b.Property(x => x.ItemName).HasMaxLength(200).IsRequired();
        b.Property(x => x.ItemNameAr).HasMaxLength(200);
    }
}

public sealed class InspectionConfig : IEntityTypeConfiguration<Inspection>
{
    public void Configure(EntityTypeBuilder<Inspection> b)
    {
        b.ToTable("inspections");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.OverallNotes).HasMaxLength(2000);
        b.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId);
        b.HasOne(x => x.Template).WithMany().HasForeignKey(x => x.TemplateId);
        b.HasMany(x => x.Results).WithOne(r => r.Inspection).HasForeignKey(r => r.InspectionId);
    }
}

public sealed class InspectionResultConfig : IEntityTypeConfiguration<InspectionResult>
{
    public void Configure(EntityTypeBuilder<InspectionResult> b)
    {
        b.ToTable("inspection_results");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.ResultStatus).HasConversion<byte>();
        b.Property(x => x.Notes).HasMaxLength(500);
        b.Property(x => x.PhotoUrl).HasMaxLength(500);
        b.HasIndex(x => new { x.InspectionId, x.TemplateItemId }).IsUnique();
        b.HasOne(x => x.TemplateItem).WithMany().HasForeignKey(x => x.TemplateItemId);
    }
}
