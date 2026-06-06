using ASMP.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ASMP.Infrastructure.Persistence.Configurations;

public sealed class CustomerConfig : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {
        b.ToTable("customers");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();

        b.Property(x => x.Type).HasConversion<byte>().IsRequired();
        b.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
        b.Property(x => x.DisplayNameAr).HasMaxLength(200);
        b.Property(x => x.Email).HasMaxLength(200);
        b.Property(x => x.Phone).HasMaxLength(30);
        b.Property(x => x.NormalizedPhone).HasMaxLength(30);
        b.Property(x => x.TaxNumber).HasMaxLength(50);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.Property(x => x.CreditLimit).HasColumnType("decimal(19,4)");
        b.Property(x => x.Balance).HasColumnType("decimal(19,4)");

        b.HasIndex(x => x.NormalizedPhone);
        b.HasIndex(x => x.DisplayName);
        b.HasIndex(x => x.IsDeleted);
    }
}
