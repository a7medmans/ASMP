namespace ASMP.Domain.Notifications;

public enum NotificationChannel : byte
{
    InApp = 1,
    Email = 2,
    WhatsApp = 3,
}

public enum NotificationType : byte
{
    System = 0,
    LowStock = 1,
    ServiceDue = 2,
    OilChangeDue = 3,
    WorkshopPromised = 4,
    WhatsAppReminder = 5,
    ApDueSoon = 6,
    ApOverdue = 7,
    Custom = 99,
}

public enum NotificationStatus : byte
{
    Pending = 1,
    Sent = 2,
    Failed = 3,
    Read = 4,
    Cancelled = 5,
}

public enum DeliveryStatus : byte
{
    Queued = 1,
    Sent = 2,
    Failed = 3,
    Skipped = 4,
}

public enum NotificationPriority : byte
{
    Low = 1,
    Normal = 2,
    High = 3,
    Urgent = 4,
}

public enum ScheduledJobStatus : byte
{
    Success = 1,
    Failed = 2,
    Running = 3,
}

public enum ScheduledJobCode
{
    LowStockScan,
    ServiceDueScan,
    OilChangeScan,
    WorkshopPromisedScan,
    ApDueScan,
}
