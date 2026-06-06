using ASMP.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ASMP.Infrastructure.Persistence.Configurations;

public sealed class VehicleMakeConfig : IEntityTypeConfiguration<VehicleMake>
{
    public void Configure(EntityTypeBuilder<VehicleMake> b)
    {
        b.ToTable("vehicle_makes");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(100);
        b.HasIndex(x => x.Name);
    }
}

public sealed class VehicleModelConfig : IEntityTypeConfiguration<VehicleModel>
{
    public void Configure(EntityTypeBuilder<VehicleModel> b)
    {
        b.ToTable("vehicle_models");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(100);
        b.HasOne(x => x.Make).WithMany(m => m.Models).HasForeignKey(x => x.MakeId);
        b.HasIndex(x => x.MakeId);
    }
}

public sealed class VehicleConfig : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> b)
    {
        b.ToTable("vehicles");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();

        b.Property(x => x.PlateNumber).HasMaxLength(20).IsRequired();
        b.Property(x => x.NormalizedPlate).HasMaxLength(20).IsRequired();
        b.Property(x => x.PlateRegion).HasMaxLength(50);
        b.Property(x => x.Vin).HasMaxLength(17);
        b.Property(x => x.Color).HasMaxLength(50);
        b.Property(x => x.MakeName).HasMaxLength(100);
        b.Property(x => x.ModelName).HasMaxLength(100);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.Property(x => x.FuelType).HasConversion<byte>();
        b.Property(x => x.Transmission).HasConversion<byte>();

        b.HasIndex(x => x.NormalizedPlate);
        b.HasIndex(x => x.Vin);
        b.HasIndex(x => x.CustomerId);
        b.HasIndex(x => x.IsDeleted);
    }
}

public sealed class MileageLogConfig : IEntityTypeConfiguration<MileageLog>
{
    public void Configure(EntityTypeBuilder<MileageLog> b)
    {
        b.ToTable("mileage_logs");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.SourceType).HasConversion<byte>().IsRequired();
        b.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId);
        b.HasIndex(x => x.VehicleId);
        b.HasIndex(x => x.RecordedAt);
    }
}

public sealed class VehicleActivityConfig : IEntityTypeConfiguration<VehicleActivity>
{
    public void Configure(EntityTypeBuilder<VehicleActivity> b)
    {
        b.ToTable("vehicle_activities");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Type).HasConversion<byte>().IsRequired();
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId);
        b.HasIndex(x => x.VehicleId);
        b.HasIndex(x => x.CreatedAt);
    }
}
