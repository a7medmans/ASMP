using ASMP.Domain.Common;

namespace ASMP.Domain.Notifications;

public sealed class NotificationTemplate
{
    public int Id { get; set; }
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string? NameAr { get; set; }
    public NotificationType NotificationType { get; set; }
    public NotificationChannel Channel { get; set; }
    public string? SubjectTemplate { get; set; }
    public string BodyTemplate { get; set; } = default!;
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}

public sealed class AppNotification : Entity
{
    public long? BranchId { get; set; }
    public long? UserId { get; set; }
    public long? CustomerId { get; set; }
    public long? VehicleId { get; set; }
    public NotificationType NotificationType { get; set; }
    public NotificationChannel Channel { get; set; }
    public NotificationPriority Priority { get; set; } = NotificationPriority.Normal;
    public string Title { get; set; } = default!;
    public string Body { get; set; } = default!;
    public string? ReferenceType { get; set; }
    public long? ReferenceId { get; set; }
    public NotificationStatus Status { get; set; } = NotificationStatus.Pending;
    public DateTime? ReadAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<NotificationDelivery> Deliveries { get; set; } = [];
}

public sealed class NotificationDelivery : Entity
{
    public long NotificationId { get; set; }
    public NotificationChannel Channel { get; set; }
    public string Recipient { get; set; } = default!;
    public DeliveryStatus Status { get; set; } = DeliveryStatus.Queued;
    public string? ProviderRef { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public AppNotification Notification { get; set; } = default!;
}

public sealed class NotificationScheduledJob
{
    public int Id { get; set; }
    public string JobCode { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string? NameAr { get; set; }
    public int IntervalMinutes { get; set; } = 60;
    public bool IsEnabled { get; set; } = true;
    public DateTime? LastRunAt { get; set; }
    public DateTime? NextRunAt { get; set; }
    public ScheduledJobStatus? LastStatus { get; set; }
    public string? LastMessage { get; set; }
}
