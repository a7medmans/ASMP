using ASMP.Application.Abstractions.Notifications;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Domain.Customers;
using ASMP.Domain.Notifications;
using ASMP.Domain.Purchases;
using ASMP.Domain.Vehicles;
using ASMP.Domain.Workshop;
using ASMP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ASMP.Infrastructure.Notifications;

internal sealed class NotificationJobProcessor(
    AsmpDbContext db,
    INotificationService notifications,
    INotificationsDataAccess data,
    IInventoryDataAccess inventory,
    ILogger<NotificationJobProcessor> log) : INotificationJobProcessor
{
    private static readonly TimeSpan DedupWindow = TimeSpan.FromHours(23);

    public async Task RunDueJobsAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var due = await db.NotificationScheduledJobs
            .Where(j => j.IsEnabled && (j.NextRunAt == null || j.NextRunAt <= now))
            .ToListAsync(ct);

        foreach (var job in due)
            await RunJobInternalAsync(job, ct);
    }

    public async Task RunJobAsync(string jobCode, CancellationToken ct = default)
    {
        var job = await db.NotificationScheduledJobs.FirstOrDefaultAsync(j => j.JobCode == jobCode, ct);
        if (job is null) throw new InvalidOperationException($"Job {jobCode} not found");
        await RunJobInternalAsync(job, ct);
    }

    private async Task RunJobInternalAsync(NotificationScheduledJob job, CancellationToken ct)
    {
        job.LastStatus = ScheduledJobStatus.Running;
        job.LastRunAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        try
        {
            var count = job.JobCode switch
            {
                nameof(ScheduledJobCode.LowStockScan) => await RunLowStockScanAsync(ct),
                nameof(ScheduledJobCode.OilChangeScan) => await RunOilChangeScanAsync(ct),
                nameof(ScheduledJobCode.ServiceDueScan) => await RunServiceDueScanAsync(ct),
                nameof(ScheduledJobCode.WorkshopPromisedScan) => await RunWorkshopPromisedScanAsync(ct),
                nameof(ScheduledJobCode.ApDueScan) => await RunApDueScanAsync(ct),
                _ => 0,
            };

            job.LastStatus = ScheduledJobStatus.Success;
            job.LastMessage = $"Processed {count} notification(s)";
        }
        catch (Exception ex)
        {
            job.LastStatus = ScheduledJobStatus.Failed;
            job.LastMessage = ex.Message;
            log.LogError(ex, "Job {Code} failed", job.JobCode);
        }

        job.NextRunAt = DateTime.UtcNow.AddMinutes(job.IntervalMinutes);
        await db.SaveChangesAsync(ct);
    }

    private async Task<int> RunLowStockScanAsync(CancellationToken ct)
    {
        var branchIds = await db.Branches.AsNoTracking().Where(b => b.IsActive).Select(b => b.Id).ToListAsync(ct);
        var sent = 0;

        foreach (var branchId in branchIds)
        {
            var items = await inventory.ListLowStockAsync(branchId, ct);
            foreach (var item in items.Take(20))
            {
                if (await data.WasRecentlySentAsync(NotificationType.LowStock, "product", item.ProductId, DedupWindow, ct))
                    continue;

                await notifications.PublishEventAsync("low_stock", new Dictionary<string, string>
                {
                    ["title"] = "تنبيه مخزون منخفض",
                    ["productName"] = item.Name,
                    ["sku"] = item.Sku,
                    ["quantity"] = item.QuantityOnHand.ToString("N2"),
                    ["minLevel"] = item.MinStockLevel.ToString("N2"),
                    ["shortage"] = item.Shortage.ToString("N2"),
                }, branchId, referenceType: "product", referenceId: item.ProductId, ct: ct);
                sent++;
            }
        }

        return sent;
    }

    private async Task<int> RunOilChangeScanAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var fullVehicles = await db.Vehicles.AsNoTracking().Where(v => v.IsActive && !v.IsDeleted).ToListAsync(ct);
        var sent = 0;

        foreach (var v in fullVehicles)
        {
            var rec = v.EvaluateOilRecommendation(today);
            if (rec.Status is not (OilChangeStatus.DueSoon or OilChangeStatus.Overdue)) continue;

            var code = rec.Status == OilChangeStatus.Overdue ? "oil_change_overdue" : "oil_change_due";
            if (await data.WasRecentlySentAsync(NotificationType.OilChangeDue, "vehicle", v.Id, DedupWindow, ct))
                continue;

            var customer = await db.Customers.AsNoTracking()
                .Where(c => c.Id == v.CustomerId)
                .Select(c => new { c.Id, c.Phone, c.Email, c.DisplayName })
                .FirstOrDefaultAsync(ct);

            await notifications.PublishEventAsync(code, new Dictionary<string, string>
            {
                ["title"] = rec.Status == OilChangeStatus.Overdue ? "تغيير زيت متأخر" : "موعد تغيير زيت قريب",
                ["plate"] = v.PlateNumber,
                ["message"] = rec.Message,
                ["phone"] = customer?.Phone ?? "",
                ["email"] = customer?.Email ?? "",
                ["customerName"] = customer?.DisplayName ?? "",
            }, customerId: customer?.Id, vehicleId: v.Id, referenceType: "vehicle", referenceId: v.Id, ct: ct);
            sent++;
        }

        return sent;
    }

    private async Task<int> RunServiceDueScanAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var sent = 0;
        var fullVehicles = await db.Vehicles.AsNoTracking().Where(v => v.IsActive && !v.IsDeleted).ToListAsync(ct);

        foreach (var v in fullVehicles)
        {
            var rec = v.EvaluateOilRecommendation(today);
            if (rec.Status == OilChangeStatus.Unknown) continue;
            if (await data.WasRecentlySentAsync(NotificationType.ServiceDue, "vehicle", v.Id, DedupWindow, ct))
                continue;

            var lastOrder = await db.ServiceOrders.AsNoTracking()
                .Where(o => o.Visit.VehicleId == v.Id)
                .OrderByDescending(o => o.CompletedAt ?? o.CreatedAt)
                .Select(o => o.CompletedAt)
                .FirstOrDefaultAsync(ct);

            if (lastOrder.HasValue && lastOrder.Value > DateTime.UtcNow.AddDays(-30))
                continue;

            await notifications.PublishEventAsync("service_due", new Dictionary<string, string>
            {
                ["title"] = "تذكير صيانة دورية",
                ["plate"] = v.PlateNumber,
                ["message"] = "يُنصح بحجز موعد صيانة للمركبة",
            }, vehicleId: v.Id, referenceType: "vehicle", referenceId: v.Id, ct: ct);
            sent++;
        }

        return sent;
    }

    private async Task<int> RunWorkshopPromisedScanAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var windowEnd = now.AddHours(2);
        var orders = await db.ServiceOrders.AsNoTracking()
            .Include(o => o.Visit).ThenInclude(v => v.Vehicle)
            .Include(o => o.Visit).ThenInclude(v => v.Customer)
            .Where(o => o.PromisedAt.HasValue && o.PromisedAt >= now && o.PromisedAt <= windowEnd &&
                o.Status != ServiceOrderStatus.Completed && o.Status != ServiceOrderStatus.Cancelled)
            .ToListAsync(ct);

        var sent = 0;
        foreach (var o in orders)
        {
            if (await data.WasRecentlySentAsync(NotificationType.WorkshopPromised, "service_order", o.Id, TimeSpan.FromHours(4), ct))
                continue;

            var c = o.Visit.Customer;
            await notifications.PublishEventAsync("workshop_promised", new Dictionary<string, string>
            {
                ["title"] = "موعد تسليم قريب",
                ["orderNumber"] = o.OrderNumber,
                ["plate"] = o.Visit.Vehicle.PlateNumber,
                ["promisedAt"] = o.PromisedAt!.Value.ToString("g"),
                ["phone"] = c.Phone ?? "",
                ["email"] = c.Email ?? "",
                ["customerName"] = c.DisplayName,
            }, o.BranchId, customerId: c.Id, vehicleId: o.Visit.VehicleId,
            referenceType: "service_order", referenceId: o.Id, ct: ct);
            sent++;
        }

        return sent;
    }

    private async Task<int> RunApDueScanAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var soon = today.AddDays(3);
        var branchIds = await db.Branches.AsNoTracking().Where(b => b.IsActive).Select(b => b.Id).ToListAsync(ct);
        var sent = 0;

        foreach (var branchId in branchIds)
        {
            var openInvoices = await db.PurchaseInvoices.AsNoTracking()
                .Include(i => i.Supplier)
                .Where(i => i.BranchId == branchId
                    && (i.Status == PurchaseInvoiceStatus.Posted || i.Status == PurchaseInvoiceStatus.PartiallyPaid)
                    && i.GrandTotal - i.PaidAmount > 0.01m
                    && i.DueDate.HasValue
                    && i.DueDate.Value <= soon)
                .ToListAsync(ct);

            foreach (var inv in openInvoices)
            {
                var isOverdue = inv.DueDate!.Value < today;
                var type = isOverdue ? NotificationType.ApOverdue : NotificationType.ApDueSoon;
                var code = isOverdue ? "ap_overdue" : "ap_due_soon";
                if (await data.WasRecentlySentAsync(type, "purchase_invoice", inv.Id, DedupWindow, ct))
                    continue;

                var balance = inv.GrandTotal - inv.PaidAmount;
                var supplierName = inv.Supplier.NameAr ?? inv.Supplier.Name;
                await notifications.PublishEventAsync(code, new Dictionary<string, string>
                {
                    ["title"] = isOverdue ? "فاتورة شراء متأخرة" : "فاتورة شراء مستحقة قريباً",
                    ["invoiceNumber"] = inv.InvoiceNumber,
                    ["supplierName"] = supplierName,
                    ["amount"] = balance.ToString("N2"),
                    ["dueDate"] = inv.DueDate!.Value.ToString("yyyy-MM-dd"),
                    ["body"] = isOverdue
                        ? $"فاتورة {inv.InvoiceNumber} للمورد {supplierName} — متأخرة منذ {inv.DueDate!.Value} — المبلغ {balance:N2}"
                        : $"فاتورة {inv.InvoiceNumber} للمورد {supplierName} — مستحقة {inv.DueDate!.Value} — المبلغ {balance:N2}",
                }, branchId, referenceType: "purchase_invoice", referenceId: inv.Id, ct: ct);
                sent++;
            }
        }

        return sent;
    }
}
