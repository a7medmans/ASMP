using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Modules.Sales.Dtos;
using ASMP.Domain.Audit;
using ASMP.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Persistence;

internal sealed class SalesDataAccess(AsmpDbContext db) : ISalesDataAccess
{
    public async Task<string> NextReturnNumberAsync(long branchId, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var prefix = $"RET-{today:yyyyMMdd}-";
        var last = await db.Set<SalesReturn>()
            .Where(r => r.BranchId == branchId && r.ReturnNumber.StartsWith(prefix))
            .OrderByDescending(r => r.ReturnNumber)
            .Select(r => r.ReturnNumber)
            .FirstOrDefaultAsync(ct);

        var seq = 1;
        if (last is not null && last.Length > prefix.Length &&
            int.TryParse(last[prefix.Length..], out var n))
            seq = n + 1;

        return $"{prefix}{seq:D4}";
    }

    public async Task<Dictionary<long, decimal>> GetReturnedQuantitiesByLineAsync(
        long invoiceId, CancellationToken ct = default) =>
        await db.Set<SalesReturnLine>()
            .Where(l => l.Return.OriginalInvoiceId == invoiceId && l.Return.Status == ReturnStatus.Posted)
            .GroupBy(l => l.OriginalLineId)
            .Select(g => new { LineId = g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.LineId, x => x.Qty, ct);

    public async Task<DailySalesReportDto> GetDailySalesReportAsync(
        long branchId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var postedStatuses = new[]
        {
            InvoiceStatus.Posted,
            InvoiceStatus.PartiallyPaid,
            InvoiceStatus.Paid,
            InvoiceStatus.Returned,
        };

        var invoices = await db.Set<SalesInvoice>()
            .Where(i => i.BranchId == branchId &&
                        i.InvoiceDate >= from && i.InvoiceDate <= to &&
                        postedStatuses.Contains(i.Status) &&
                        !(i.Status == InvoiceStatus.Draft && i.InvoiceType == InvoiceType.Pos))
            .GroupBy(i => i.InvoiceDate)
            .Select(g => new DailySalesRowDto(
                g.Key,
                g.Count(),
                g.Sum(x => x.GrandTotal),
                g.Sum(x => x.DiscountAmount),
                g.Sum(x => x.TaxAmount),
                g.Sum(x => x.Subtotal + x.TaxAmount - x.DiscountAmount),
                g.Count(x => x.InvoiceType == InvoiceType.Pos),
                g.Count(x => x.InvoiceType == InvoiceType.ServiceOrder),
                0m))
            .ToListAsync(ct);

        var returns = await db.Set<SalesReturn>()
            .Where(r => r.BranchId == branchId &&
                        r.ReturnDate >= from && r.ReturnDate <= to &&
                        r.Status == ReturnStatus.Posted)
            .GroupBy(r => r.ReturnDate)
            .Select(g => new { Date = g.Key, Total = g.Sum(x => x.GrandTotal) })
            .ToDictionaryAsync(x => x.Date, x => x.Total, ct);

        var cogsByDate = await db.SalesInvoiceLines.AsNoTracking()
            .Join(db.Set<SalesInvoice>().AsNoTracking(), l => l.InvoiceId, i => i.Id, (l, i) => new { l, i })
            .Where(x => x.i.BranchId == branchId &&
                        x.i.InvoiceDate >= from && x.i.InvoiceDate <= to &&
                        postedStatuses.Contains(x.i.Status) &&
                        !(x.i.Status == InvoiceStatus.Draft && x.i.InvoiceType == InvoiceType.Pos))
            .GroupBy(x => x.i.InvoiceDate)
            .Select(g => new { Date = g.Key, Cogs = g.Sum(x => x.l.CostAmount ?? 0) })
            .ToDictionaryAsync(x => x.Date, x => x.Cogs, ct);

        var rows = invoices.Select(row =>
        {
            returns.TryGetValue(row.Date, out var ret);
            cogsByDate.TryGetValue(row.Date, out var cogs);
            return row with { ReturnsTotal = ret, CogsTotal = cogs };
        }).ToList();

        var returnOnlyDates = returns.Keys.Except(rows.Select(r => r.Date));
        foreach (var d in returnOnlyDates)
        {
            returns.TryGetValue(d, out var ret);
            rows.Add(new DailySalesRowDto(d, 0, 0, 0, 0, 0, 0, 0, 0, ret));
        }

        rows = rows.OrderBy(r => r.Date).ToList();

        return new DailySalesReportDto(
            from, to, branchId, rows,
            rows.Sum(r => r.InvoiceCount),
            rows.Sum(r => r.GrossSales),
            rows.Sum(r => r.DiscountTotal),
            rows.Sum(r => r.TaxTotal),
            rows.Sum(r => r.NetSales),
            rows.Sum(r => r.ReturnsTotal),
            rows.Sum(r => r.CogsTotal));
    }

    public async Task<IReadOnlyList<AuditEventDto>> ListAuditForInvoiceAsync(
        long invoiceId, CancellationToken ct = default)
    {
        var returnIds = await db.Set<SalesReturn>()
            .Where(r => r.OriginalInvoiceId == invoiceId)
            .Select(r => r.Id)
            .ToListAsync(ct);

        var ids = new List<long> { invoiceId };
        ids.AddRange(returnIds);

        return await db.Set<AuditEvent>()
            .AsNoTracking()
            .Where(e => e.EntitySchema == "sales" && ids.Contains(e.EntityId))
            .OrderByDescending(e => e.OccurredAt)
            .Take(100)
            .Select(e => new AuditEventDto(e.Id, e.OccurredAt, e.UserId, e.Action, e.OldValues, e.NewValues))
            .ToListAsync(ct);
    }
}
