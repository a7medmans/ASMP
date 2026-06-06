using ASMP.Application.Modules.Notifications.Dtos;
using ASMP.Domain.Common;
using ASMP.Domain.Notifications;

namespace ASMP.Application.Abstractions.Persistence;

public interface INotificationsDataAccess
{
    Task<int> GetUnreadCountAsync(long userId, CancellationToken ct = default);
    Task<NotificationAlertsDto> GetAlertsSummaryAsync(long branchId, CancellationToken ct = default);
    Task<bool> WasRecentlySentAsync(NotificationType type, string referenceType, long referenceId, TimeSpan within, CancellationToken ct = default);

    Task<IReadOnlyList<NotificationTemplateDto>> ListTemplatesAsync(CancellationToken ct = default);
    Task<NotificationTemplateDto?> GetTemplateAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<ScheduledJobDto>> ListScheduledJobsAsync(CancellationToken ct = default);
    Task<ScheduledJobDto?> GetScheduledJobAsync(int id, CancellationToken ct = default);

    Task<Result<NotificationTemplateDto>> UpdateTemplateAsync(int id, UpdateNotificationTemplateRequest request, CancellationToken ct = default);
    Task<Result<ScheduledJobDto>> UpdateScheduledJobAsync(int id, UpdateScheduledJobRequest request, CancellationToken ct = default);
}
