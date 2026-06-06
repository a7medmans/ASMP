using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Notifications.Dtos;
using ASMP.Domain.Common;
using ASMP.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Notifications.Queries;

public sealed record ListNotificationsQuery(PagedRequest Request, bool? UnreadOnly)
    : IQuery<PagedResult<NotificationListItemDto>>;

internal sealed class ListNotificationsQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<ListNotificationsQuery, PagedResult<NotificationListItemDto>>
{
    public async Task<PagedResult<NotificationListItemDto>> HandleAsync(ListNotificationsQuery query, CancellationToken ct)
    {
        if (!user.UserId.HasValue)
            return new PagedResult<NotificationListItemDto>([], 1, 20, 0);

        var req = query.Request;
        var q = uow.Repository<AppNotification>().QueryNoTracking()
            .Where(n => n.Channel == NotificationChannel.InApp &&
                (n.UserId == null || n.UserId == user.UserId));

        if (!user.IsGlobalAdmin && user.BranchId.HasValue)
            q = q.Where(n => n.BranchId == null || n.BranchId == user.BranchId);

        if (query.UnreadOnly == true)
            q = q.Where(n => n.Status == NotificationStatus.Sent);

        var total = await q.LongCountAsync(ct);
        var items = await q.OrderByDescending(n => n.CreatedAt)
            .Skip(req.Skip).Take(req.SafePageSize)
            .Select(n => new NotificationListItemDto(
                n.Id, n.PublicId, (byte)n.NotificationType, (byte)n.Channel, (byte)n.Priority, (byte)n.Status,
                n.Title, n.Body, n.CreatedAt, n.ReadAt, n.ReferenceType, n.ReferenceId))
            .ToListAsync(ct);

        return new PagedResult<NotificationListItemDto>(items, req.SafePage, req.SafePageSize, total);
    }
}

public sealed record GetUnreadCountQuery() : IQuery<int>;

internal sealed class GetUnreadCountQueryHandler(INotificationsDataAccess data, ICurrentUser user)
    : IQueryHandler<GetUnreadCountQuery, int>
{
    public async Task<int> HandleAsync(GetUnreadCountQuery query, CancellationToken ct)
    {
        if (!user.UserId.HasValue) return 0;
        return await data.GetUnreadCountAsync(user.UserId.Value, ct);
    }
}

public sealed record GetNotificationQuery(long Id) : IQuery<Result<NotificationDetailDto>>;

internal sealed class GetNotificationQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<GetNotificationQuery, Result<NotificationDetailDto>>
{
    public async Task<Result<NotificationDetailDto>> HandleAsync(GetNotificationQuery query, CancellationToken ct)
    {
        var n = await uow.Repository<AppNotification>().QueryNoTracking()
            .Where(x => x.Id == query.Id)
            .Select(x => new NotificationDetailDto(
                x.Id, x.PublicId, (byte)x.NotificationType, (byte)x.Channel, (byte)x.Priority, (byte)x.Status,
                x.Title, x.Body, x.CreatedAt, x.ReadAt, x.CustomerId, x.VehicleId, x.ReferenceType, x.ReferenceId,
                x.Deliveries.Select(d => new DeliveryDto(
                    d.Id, (byte)d.Channel, d.Recipient, (byte)d.Status, d.SentAt, d.ErrorMessage)).ToList()))
            .FirstOrDefaultAsync(ct);

        return n is null ? Error.NotFound("Notification.NotFound", "الإشعار غير موجود") : n;
    }
}

public sealed record ListNotificationTemplatesQuery() : IQuery<IReadOnlyList<NotificationTemplateDto>>;

internal sealed class ListNotificationTemplatesQueryHandler(INotificationsDataAccess data)
    : IQueryHandler<ListNotificationTemplatesQuery, IReadOnlyList<NotificationTemplateDto>>
{
    public Task<IReadOnlyList<NotificationTemplateDto>> HandleAsync(ListNotificationTemplatesQuery query, CancellationToken ct) =>
        data.ListTemplatesAsync(ct);
}

public sealed record ListScheduledJobsQuery() : IQuery<IReadOnlyList<ScheduledJobDto>>;

internal sealed class ListScheduledJobsQueryHandler(INotificationsDataAccess data)
    : IQueryHandler<ListScheduledJobsQuery, IReadOnlyList<ScheduledJobDto>>
{
    public Task<IReadOnlyList<ScheduledJobDto>> HandleAsync(ListScheduledJobsQuery query, CancellationToken ct) =>
        data.ListScheduledJobsAsync(ct);
}

public sealed record GetNotificationAlertsQuery(long? BranchId) : IQuery<NotificationAlertsDto>;

internal sealed class GetNotificationAlertsQueryHandler(INotificationsDataAccess data, ICurrentUser user)
    : IQueryHandler<GetNotificationAlertsQuery, NotificationAlertsDto>
{
    public async Task<NotificationAlertsDto> HandleAsync(GetNotificationAlertsQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure)
            return new NotificationAlertsDto(0, 0, 0, 0, 0);

        var summary = await data.GetAlertsSummaryAsync(branch.Value, ct);
        var unread = user.UserId.HasValue ? await data.GetUnreadCountAsync(user.UserId.Value, ct) : 0;
        return summary with { UnreadInApp = unread };
    }
}
