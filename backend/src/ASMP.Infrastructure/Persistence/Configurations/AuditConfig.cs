using ASMP.Domain.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ASMP.Infrastructure.Persistence.Configurations;

public sealed class AuditEventConfig : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> b)
    {
        b.ToTable("audit_events");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.EntitySchema).HasMaxLength(50).IsRequired();
        b.Property(x => x.EntityTable).HasMaxLength(100).IsRequired();
        b.Property(x => x.Action).HasMaxLength(20).IsRequired();
        b.Property(x => x.CorrelationId).HasMaxLength(100);
        b.HasIndex(x => x.OccurredAt);
        b.HasIndex(x => new { x.EntitySchema, x.EntityTable, x.EntityId });
    }
}
