using ASMP.Domain.Notifications;

namespace ASMP.Application.Abstractions.Notifications;

public sealed record SendNotificationRequest(
    NotificationType Type,
    string Title,
    string Body,
    long? BranchId = null,
    long? UserId = null,
    long? CustomerId = null,
    long? VehicleId = null,
    string? ReferenceType = null,
    long? ReferenceId = null,
    NotificationPriority Priority = NotificationPriority.Normal,
    IReadOnlyList<NotificationChannel>? Channels = null,
    string? EmailTo = null,
    string? PhoneTo = null,
    string? TemplateCode = null,
    IReadOnlyDictionary<string, string>? TemplateData = null);

public sealed record SendNotificationResult(long NotificationId, IReadOnlyList<long> DeliveryIds);

public interface INotificationService
{
    Task<SendNotificationResult> SendAsync(SendNotificationRequest request, CancellationToken ct = default);

    Task PublishEventAsync(
        string eventCode,
        IReadOnlyDictionary<string, string> data,
        long? branchId = null,
        long? userId = null,
        long? customerId = null,
        long? vehicleId = null,
        string? referenceType = null,
        long? referenceId = null,
        CancellationToken ct = default);
}

public interface INotificationJobProcessor
{
    Task RunDueJobsAsync(CancellationToken ct = default);
    Task RunJobAsync(string jobCode, CancellationToken ct = default);
}
