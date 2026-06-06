using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Notifications;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Modules.Notifications.Dtos;
using ASMP.Application.Modules.Notifications.Queries;
using ASMP.Domain.Common;
using ASMP.Domain.Notifications;
using NotificationType = ASMP.Domain.Notifications.NotificationType;
using NotificationChannel = ASMP.Domain.Notifications.NotificationChannel;
using ASMP.Application.Auth;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Notifications.Commands;

public sealed record MarkNotificationReadCommand(long Id, long UserId) : ICommand<Result>;

internal sealed class MarkNotificationReadCommandHandler(IUnitOfWork uow)
    : ICommandHandler<MarkNotificationReadCommand, Result>
{
    public async Task<Result> HandleAsync(MarkNotificationReadCommand command, CancellationToken ct)
    {
        var n = await uow.Repository<AppNotification>().GetByIdAsync(command.Id, ct);
        if (n is null) return Error.NotFound("Notification.NotFound", "الإشعار غير موجود");

        n.Status = NotificationStatus.Read;
        n.ReadAt = DateTime.UtcNow;
        uow.Repository<AppNotification>().Update(n);
        await uow.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed record MarkAllNotificationsReadCommand(long UserId) : ICommand<Result<int>>;

internal sealed class MarkAllNotificationsReadCommandHandler(IUnitOfWork uow, ICurrentUser user)
    : ICommandHandler<MarkAllNotificationsReadCommand, Result<int>>
{
    public async Task<Result<int>> HandleAsync(MarkAllNotificationsReadCommand command, CancellationToken ct)
    {
        var q = uow.Repository<AppNotification>().Query()
            .Where(n => n.Channel == NotificationChannel.InApp && n.Status == NotificationStatus.Sent &&
                (n.UserId == null || n.UserId == command.UserId));

        if (!user.IsGlobalAdmin && user.BranchId.HasValue)
            q = q.Where(n => n.BranchId == null || n.BranchId == user.BranchId);

        var items = await q.ToListAsync(ct);
        var now = DateTime.UtcNow;
        foreach (var n in items)
        {
            n.Status = NotificationStatus.Read;
            n.ReadAt = now;
            uow.Repository<AppNotification>().Update(n);
        }

        await uow.SaveChangesAsync(ct);
        return items.Count;
    }
}

public sealed record UpdateNotificationTemplateCommand(int Id, UpdateNotificationTemplateRequest Request)
    : ICommand<Result<NotificationTemplateDto>>;

internal sealed class UpdateNotificationTemplateCommandHandler(INotificationsDataAccess data)
    : ICommandHandler<UpdateNotificationTemplateCommand, Result<NotificationTemplateDto>>
{
    public Task<Result<NotificationTemplateDto>> HandleAsync(UpdateNotificationTemplateCommand command, CancellationToken ct) =>
        data.UpdateTemplateAsync(command.Id, command.Request, ct);
}

public sealed record UpdateScheduledJobCommand(int Id, UpdateScheduledJobRequest Request)
    : ICommand<Result<ScheduledJobDto>>;

internal sealed class UpdateScheduledJobCommandHandler(INotificationsDataAccess data)
    : ICommandHandler<UpdateScheduledJobCommand, Result<ScheduledJobDto>>
{
    public Task<Result<ScheduledJobDto>> HandleAsync(UpdateScheduledJobCommand command, CancellationToken ct) =>
        data.UpdateScheduledJobAsync(command.Id, command.Request, ct);
}

public sealed record RunScheduledJobsCommand(string? JobCode) : ICommand<Result<string>>;

internal sealed class RunScheduledJobsCommandHandler(INotificationJobProcessor processor)
    : ICommandHandler<RunScheduledJobsCommand, Result<string>>
{
    public async Task<Result<string>> HandleAsync(RunScheduledJobsCommand command, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(command.JobCode))
        {
            await processor.RunJobAsync(command.JobCode!, ct);
            return $"تم تشغيل {command.JobCode}";
        }

        await processor.RunDueJobsAsync(ct);
        return "تم تشغيل المهام المستحقة";
    }
}

public sealed record SendTestNotificationCommand(SendTestNotificationRequest Request, long? UserId)
    : ICommand<Result<long>>;

internal sealed class SendTestNotificationCommandHandler(INotificationService notifications)
    : ICommandHandler<SendTestNotificationCommand, Result<long>>
{
    public async Task<Result<long>> HandleAsync(SendTestNotificationCommand command, CancellationToken ct)
    {
        var req = command.Request;
        var channels = new List<NotificationChannel> { NotificationChannel.InApp };
        if (req.Channel == 2) channels.Add(NotificationChannel.Email);
        if (req.Channel == 3) channels.Add(NotificationChannel.WhatsApp);

        var result = await notifications.SendAsync(new SendNotificationRequest(
            NotificationType.System,
            "إشعار تجريبي",
            "هذا إشعار تجريبي من نظام ASMP",
            UserId: command.UserId,
            Channels: channels,
            EmailTo: req.EmailTo,
            PhoneTo: req.PhoneTo,
            TemplateCode: req.TemplateCode,
            TemplateData: new Dictionary<string, string>
            {
                ["title"] = "إشعار تجريبي",
                ["customerName"] = "عميل تجريبي",
                ["plate"] = "ABC 1234",
            }), ct);

        return result.NotificationId;
    }
}

public sealed record PublishNotificationEventCommand(PublishEventRequest Request, long? UserId)
    : ICommand<Result>;

internal sealed class PublishNotificationEventCommandHandler(INotificationService notifications)
    : ICommandHandler<PublishNotificationEventCommand, Result>
{
    public async Task<Result> HandleAsync(PublishNotificationEventCommand command, CancellationToken ct)
    {
        var req = command.Request;
        await notifications.PublishEventAsync(
            req.EventCode, req.Data, req.BranchId, command.UserId, req.CustomerId, req.VehicleId, ct: ct);
        return Result.Success();
    }
}
