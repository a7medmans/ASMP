namespace ASMP.Application.Modules.Notifications.Dtos;

public sealed record NotificationListItemDto(
    long Id, Guid PublicId, byte Type, byte Channel, byte Priority, byte Status,
    string Title, string Body, DateTime CreatedAt, DateTime? ReadAt,
    string? ReferenceType, long? ReferenceId);

public sealed record NotificationDetailDto(
    long Id, Guid PublicId, byte Type, byte Channel, byte Priority, byte Status,
    string Title, string Body, DateTime CreatedAt, DateTime? ReadAt,
    long? CustomerId, long? VehicleId, string? ReferenceType, long? ReferenceId,
    IReadOnlyList<DeliveryDto> Deliveries);

public sealed record DeliveryDto(long Id, byte Channel, string Recipient, byte Status, DateTime? SentAt, string? ErrorMessage);

public sealed record NotificationTemplateDto(
    int Id, string Code, string Name, string? NameAr, byte NotificationType, byte Channel,
    string? SubjectTemplate, string BodyTemplate, bool IsActive);

public sealed record UpdateNotificationTemplateRequest(
    string Name, string? NameAr, string? SubjectTemplate, string BodyTemplate, bool IsActive);

public sealed record ScheduledJobDto(
    int Id, string JobCode, string Name, string? NameAr, int IntervalMinutes, bool IsEnabled,
    DateTime? LastRunAt, DateTime? NextRunAt, byte? LastStatus, string? LastMessage);

public sealed record UpdateScheduledJobRequest(int IntervalMinutes, bool IsEnabled);

public sealed record NotificationAlertsDto(
    int LowStockCount,
    int OilChangeDueSoon,
    int OilChangeOverdue,
    int PromisedOrdersToday,
    int UnreadInApp,
    int ApDueSoon = 0,
    int ApOverdue = 0);

public sealed record SendTestNotificationRequest(
    byte Channel, string? EmailTo, string? PhoneTo, string TemplateCode);

public sealed record PublishEventRequest(
    string EventCode,
    Dictionary<string, string> Data,
    long? BranchId,
    long? CustomerId,
    long? VehicleId);
