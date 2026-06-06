using ASMP.Domain.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ASMP.Infrastructure.Persistence.Configurations;

public sealed class NotificationTemplateConfig : IEntityTypeConfiguration<NotificationTemplate>
{
    public void Configure(EntityTypeBuilder<NotificationTemplate> b)
    {
        b.ToTable("notification_templates");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(200);
        b.Property(x => x.NotificationType).HasConversion<byte>();
        b.Property(x => x.Channel).HasConversion<byte>();
        b.Property(x => x.SubjectTemplate).HasMaxLength(500);
        b.HasIndex(x => new { x.Code, x.Channel }).IsUnique();
    }
}

public sealed class AppNotificationConfig : IEntityTypeConfiguration<AppNotification>
{
    public void Configure(EntityTypeBuilder<AppNotification> b)
    {
        b.ToTable("notifications");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.NotificationType).HasConversion<byte>();
        b.Property(x => x.Channel).HasConversion<byte>();
        b.Property(x => x.Priority).HasConversion<byte>();
        b.Property(x => x.Status).HasConversion<byte>();
        b.Property(x => x.Title).HasMaxLength(300).IsRequired();
        b.Property(x => x.ReferenceType).HasMaxLength(50);
        b.HasIndex(x => new { x.UserId, x.Status, x.CreatedAt });
        b.HasMany(x => x.Deliveries).WithOne(d => d.Notification).HasForeignKey(d => d.NotificationId);
    }
}

public sealed class NotificationDeliveryConfig : IEntityTypeConfiguration<NotificationDelivery>
{
    public void Configure(EntityTypeBuilder<NotificationDelivery> b)
    {
        b.ToTable("notification_deliveries");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Channel).HasConversion<byte>();
        b.Property(x => x.Recipient).HasMaxLength(200).IsRequired();
        b.Property(x => x.Status).HasConversion<byte>();
        b.Property(x => x.ProviderRef).HasMaxLength(200);
        b.Property(x => x.ErrorMessage).HasMaxLength(1000);
    }
}

public sealed class NotificationScheduledJobConfig : IEntityTypeConfiguration<NotificationScheduledJob>
{
    public void Configure(EntityTypeBuilder<NotificationScheduledJob> b)
    {
        b.ToTable("notification_scheduled_jobs");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.JobCode).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.JobCode).IsUnique();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(200);
        b.Property(x => x.LastMessage).HasMaxLength(500);
        b.Property(x => x.LastStatus).HasConversion<byte>();
    }
}
