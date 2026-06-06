using ASMP.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ASMP.Infrastructure.Persistence.Configurations;

public sealed class CustomerNoteConfig : IEntityTypeConfiguration<CustomerNote>
{
    public void Configure(EntityTypeBuilder<CustomerNote> b)
    {
        b.ToTable("customer_notes");
        b.HasKey(x => x.Id);
        b.Property(x => x.Content).HasMaxLength(4000).IsRequired();
        b.HasIndex(x => new { x.CustomerId, x.IsDeleted });
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class CustomerActivityConfig : IEntityTypeConfiguration<CustomerActivity>
{
    public void Configure(EntityTypeBuilder<CustomerActivity> b)
    {
        b.ToTable("customer_activities");
        b.HasKey(x => x.Id);
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.Property(x => x.Type).HasConversion<byte>();
        b.HasIndex(x => new { x.CustomerId, x.CreatedAt });
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
    }
}
