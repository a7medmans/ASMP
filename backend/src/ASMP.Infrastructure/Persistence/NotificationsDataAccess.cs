using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Common;
using ASMP.Application.Modules.Notifications.Dtos;
using ASMP.Domain.Common;
using ASMP.Domain.Notifications;
using ASMP.Domain.Purchases;
using ASMP.Domain.Vehicles;
using ASMP.Domain.Workshop;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Persistence;

internal sealed class NotificationsDataAccess(AsmpDbContext db) : INotificationsDataAccess
{
    public Task<int> GetUnreadCountAsync(long userId, CancellationToken ct = default) =>
        db.AppNotifications.AsNoTracking()
            .CountAsync(n => n.UserId == userId && n.Channel == NotificationChannel.InApp &&
                n.Status == NotificationStatus.Sent, ct);

    public async Task<NotificationAlertsDto> GetAlertsSummaryAsync(long branchId, CancellationToken ct = default)
    {
        var lowStock = await db.InventoryStocks.AsNoTracking()
            .Where(s => s.BranchId == branchId)
            .Join(db.Products.AsNoTracking().Where(p => !p.IsDeleted && p.IsActive),
                s => s.ProductId, p => p.Id, (s, p) => new { s.QuantityOnHand, p.MinStockLevel })
            .CountAsync(x => x.QuantityOnHand <= x.MinStockLevel, ct);

        var vehicles = await db.Vehicles.AsNoTracking().Where(v => v.IsActive && !v.IsDeleted).ToListAsync(ct);
        var today = AppDates.Today;
        var dueSoon = vehicles.Count(v => v.EvaluateOilRecommendation(today).Status == OilChangeStatus.DueSoon);
        var overdue = vehicles.Count(v => v.EvaluateOilRecommendation(today).Status == OilChangeStatus.Overdue);

        var todayEnd = DateTime.UtcNow.Date.AddDays(1);
        var promisedToday = await db.ServiceOrders.AsNoTracking()
            .CountAsync(o => o.BranchId == branchId && o.PromisedAt.HasValue &&
                o.PromisedAt >= DateTime.UtcNow.Date && o.PromisedAt < todayEnd &&
                o.Status != ServiceOrderStatus.Completed && o.Status != ServiceOrderStatus.Cancelled &&
                o.Status != ServiceOrderStatus.Invoiced, ct);

        var soon = today.AddDays(3);
        var openAp = db.PurchaseInvoices.AsNoTracking()
            .Where(i => i.BranchId == branchId
                && (i.Status == PurchaseInvoiceStatus.Posted || i.Status == PurchaseInvoiceStatus.PartiallyPaid)
                && i.GrandTotal - i.PaidAmount > 0.01m
                && i.DueDate.HasValue);

        var apDueSoon = await openAp.CountAsync(i => i.DueDate!.Value >= today && i.DueDate!.Value <= soon, ct);
        var apOverdue = await openAp.CountAsync(i => i.DueDate!.Value < today, ct);

        return new NotificationAlertsDto(lowStock, dueSoon, overdue, promisedToday, 0, apDueSoon, apOverdue);
    }

    public Task<bool> WasRecentlySentAsync(
        NotificationType type, string referenceType, long referenceId, TimeSpan within, CancellationToken ct = default)
    {
        var since = DateTime.UtcNow - within;
        return db.AppNotifications.AsNoTracking()
            .AnyAsync(n => n.NotificationType == type && n.ReferenceType == referenceType &&
                n.ReferenceId == referenceId && n.CreatedAt >= since, ct);
    }

    public async Task<IReadOnlyList<NotificationTemplateDto>> ListTemplatesAsync(CancellationToken ct = default) =>
        await db.NotificationTemplates.AsNoTracking().OrderBy(t => t.SortOrder).ThenBy(t => t.Code)
            .Select(t => new NotificationTemplateDto(
                t.Id, t.Code, t.Name, t.NameAr, (byte)t.NotificationType, (byte)t.Channel,
                t.SubjectTemplate, t.BodyTemplate, t.IsActive))
            .ToListAsync(ct);

    public Task<NotificationTemplateDto?> GetTemplateAsync(int id, CancellationToken ct = default) =>
        db.NotificationTemplates.AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new NotificationTemplateDto(
                t.Id, t.Code, t.Name, t.NameAr, (byte)t.NotificationType, (byte)t.Channel,
                t.SubjectTemplate, t.BodyTemplate, t.IsActive))
            .FirstOrDefaultAsync(ct)!;

    public async Task<IReadOnlyList<ScheduledJobDto>> ListScheduledJobsAsync(CancellationToken ct = default) =>
        await db.NotificationScheduledJobs.AsNoTracking().OrderBy(j => j.JobCode)
            .Select(j => new ScheduledJobDto(
                j.Id, j.JobCode, j.Name, j.NameAr, j.IntervalMinutes, j.IsEnabled,
                j.LastRunAt, j.NextRunAt, j.LastStatus != null ? (byte?)j.LastStatus : null, j.LastMessage))
            .ToListAsync(ct);

    public Task<ScheduledJobDto?> GetScheduledJobAsync(int id, CancellationToken ct = default) =>
        db.NotificationScheduledJobs.AsNoTracking()
            .Where(j => j.Id == id)
            .Select(j => new ScheduledJobDto(
                j.Id, j.JobCode, j.Name, j.NameAr, j.IntervalMinutes, j.IsEnabled,
                j.LastRunAt, j.NextRunAt, j.LastStatus != null ? (byte?)j.LastStatus : null, j.LastMessage))
            .FirstOrDefaultAsync(ct)!;

    public async Task<Result<NotificationTemplateDto>> UpdateTemplateAsync(
        int id, UpdateNotificationTemplateRequest request, CancellationToken ct = default)
    {
        var tpl = await db.NotificationTemplates.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (tpl is null) return Error.NotFound("Template.NotFound", "القالب غير موجود");

        tpl.Name = request.Name.Trim();
        tpl.NameAr = request.NameAr?.Trim();
        tpl.SubjectTemplate = request.SubjectTemplate?.Trim();
        tpl.BodyTemplate = request.BodyTemplate.Trim();
        tpl.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);
        return (await GetTemplateAsync(id, ct))!;
    }

    public async Task<Result<ScheduledJobDto>> UpdateScheduledJobAsync(
        int id, UpdateScheduledJobRequest request, CancellationToken ct = default)
    {
        var job = await db.NotificationScheduledJobs.FirstOrDefaultAsync(j => j.Id == id, ct);
        if (job is null) return Error.NotFound("Job.NotFound", "المهمة غير موجودة");

        job.IntervalMinutes = Math.Max(5, request.IntervalMinutes);
        job.IsEnabled = request.IsEnabled;
        if (job.NextRunAt is null || job.NextRunAt < DateTime.UtcNow)
            job.NextRunAt = DateTime.UtcNow.AddMinutes(job.IntervalMinutes);

        await db.SaveChangesAsync(ct);
        return (await GetScheduledJobAsync(id, ct))!;
    }
}
