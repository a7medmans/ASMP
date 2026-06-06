using ASMP.Application.Abstractions.Notifications;
using ASMP.Domain.Notifications;
using ASMP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ASMP.Infrastructure.Notifications;

internal sealed class NotificationService(
    AsmpDbContext db,
    IEmailSender email,
    IWhatsAppSender whatsApp,
    ILogger<NotificationService> log) : INotificationService
{
    public async Task<SendNotificationResult> SendAsync(SendNotificationRequest request, CancellationToken ct = default)
    {
        var channels = request.Channels ?? [NotificationChannel.InApp];
        var title = request.Title;
        var body = request.Body;

        if (!string.IsNullOrWhiteSpace(request.TemplateCode))
        {
            var templates = await db.NotificationTemplates.AsNoTracking()
                .Where(t => t.Code == request.TemplateCode && t.IsActive)
                .ToListAsync(ct);
            var inAppTpl = templates.FirstOrDefault(t => t.Channel == NotificationChannel.InApp);
            if (inAppTpl is not null)
            {
                title = NotificationTemplateRenderer.Render(inAppTpl.SubjectTemplate ?? request.Title, request.TemplateData);
                body = NotificationTemplateRenderer.Render(inAppTpl.BodyTemplate, request.TemplateData);
            }
        }

        var notification = new AppNotification
        {
            BranchId = request.BranchId,
            UserId = request.UserId,
            CustomerId = request.CustomerId,
            VehicleId = request.VehicleId,
            NotificationType = request.Type,
            Channel = NotificationChannel.InApp,
            Priority = request.Priority,
            Title = title,
            Body = body,
            ReferenceType = request.ReferenceType,
            ReferenceId = request.ReferenceId,
            Status = NotificationStatus.Sent,
            CreatedAt = DateTime.UtcNow,
        };

        db.AppNotifications.Add(notification);
        await db.SaveChangesAsync(ct);

        var deliveryIds = new List<long>();

        foreach (var channel in channels.Distinct())
        {
            if (channel == NotificationChannel.InApp) continue;

            var tpl = !string.IsNullOrWhiteSpace(request.TemplateCode)
                ? await db.NotificationTemplates.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Code == request.TemplateCode && t.Channel == channel && t.IsActive, ct)
                : null;

            var chTitle = tpl?.SubjectTemplate is not null
                ? NotificationTemplateRenderer.Render(tpl.SubjectTemplate, request.TemplateData)
                : title;
            var chBody = tpl is not null
                ? NotificationTemplateRenderer.Render(tpl.BodyTemplate, request.TemplateData)
                : body;

            string? recipient = channel switch
            {
                NotificationChannel.Email => request.EmailTo,
                NotificationChannel.WhatsApp => request.PhoneTo,
                _ => null,
            };

            if (string.IsNullOrWhiteSpace(recipient))
            {
                log.LogDebug("Skipping {Channel} — no recipient", channel);
                continue;
            }

            var delivery = new NotificationDelivery
            {
                NotificationId = notification.Id,
                Channel = channel,
                Recipient = recipient.Trim(),
                Status = DeliveryStatus.Queued,
                CreatedAt = DateTime.UtcNow,
            };

            db.NotificationDeliveries.Add(delivery);
            await db.SaveChangesAsync(ct);

            try
            {
                if (channel == NotificationChannel.Email)
                {
                    var ok = await email.SendAsync(new EmailMessage(recipient, chTitle, chBody), ct);
                    delivery.Status = ok ? DeliveryStatus.Sent : DeliveryStatus.Failed;
                    delivery.SentAt = ok ? DateTime.UtcNow : null;
                    if (!ok) delivery.ErrorMessage = "فشل إرسال البريد";
                }
                else if (channel == NotificationChannel.WhatsApp)
                {
                    var (ok, providerRef, err) = await whatsApp.SendAsync(new WhatsAppMessage(recipient, chBody), ct);
                    delivery.Status = ok ? DeliveryStatus.Sent : DeliveryStatus.Failed;
                    delivery.ProviderRef = providerRef;
                    delivery.ErrorMessage = err;
                    delivery.SentAt = ok ? DateTime.UtcNow : null;
                }
            }
            catch (Exception ex)
            {
                delivery.Status = DeliveryStatus.Failed;
                delivery.ErrorMessage = ex.Message;
                log.LogError(ex, "Delivery failed for notification {Id}", notification.Id);
            }

            db.NotificationDeliveries.Update(delivery);
            await db.SaveChangesAsync(ct);
            deliveryIds.Add(delivery.Id);
        }

        return new SendNotificationResult(notification.Id, deliveryIds);
    }

    public async Task PublishEventAsync(
        string eventCode,
        IReadOnlyDictionary<string, string> data,
        long? branchId = null,
        long? userId = null,
        long? customerId = null,
        long? vehicleId = null,
        string? referenceType = null,
        long? referenceId = null,
        CancellationToken ct = default)
    {
        var templates = await db.NotificationTemplates.AsNoTracking()
            .Where(t => t.Code == eventCode && t.IsActive)
            .ToListAsync(ct);
        if (templates.Count == 0) return;

        var title = data.TryGetValue("title", out var t) ? t : eventCode;
        var body = data.TryGetValue("body", out var b) ? b : string.Join("\n", data.Select(kv => $"{kv.Key}: {kv.Value}"));

        NotificationType type = eventCode switch
        {
            "low_stock" => NotificationType.LowStock,
            "oil_change_due" => NotificationType.OilChangeDue,
            "service_due" => NotificationType.ServiceDue,
            "workshop_promised" => NotificationType.WorkshopPromised,
            "ap_due_soon" => NotificationType.ApDueSoon,
            "ap_overdue" => NotificationType.ApOverdue,
            _ => NotificationType.System,
        };

        var channels = templates.Select(x => x.Channel).Distinct().ToList();
        await SendAsync(new SendNotificationRequest(
            type, title, body, branchId, userId, customerId, vehicleId,
            referenceType, referenceId,
            TemplateCode: eventCode,
            TemplateData: data,
            Channels: channels,
            EmailTo: data.GetValueOrDefault("email"),
            PhoneTo: data.GetValueOrDefault("phone")), ct);
    }
}
