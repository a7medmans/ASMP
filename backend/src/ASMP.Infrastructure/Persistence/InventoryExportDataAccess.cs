using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Common;
using ASMP.Application.Modules.Reports.Dtos;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Persistence;

internal sealed class InventoryExportDataAccess(AsmpDbContext db) : IInventoryExportDataAccess
{
    public async Task<InventoryReportExportBundleDto> LoadLedgerDetailsAsync(
        long branchId,
        string branchName,
        DateOnly dateFrom,
        DateOnly dateTo,
        int? categoryId,
        bool onlyUncategorized,
        CancellationToken ct)
    {
        var categoryFilterActive = categoryId.HasValue || onlyUncategorized;
        var fromDt = dateFrom.ToDateTime(TimeOnly.MinValue);
        var toDt = dateTo.ToDateTime(TimeOnly.MaxValue);

        var query =
            from e in db.InventoryLedger.AsNoTracking()
            join p in db.Products.AsNoTracking() on e.ProductId equals p.Id
            join c in db.Categories.AsNoTracking() on p.CategoryId equals c.Id into cj
            from c in cj.DefaultIfEmpty()
            where e.BranchId == branchId && e.OccurredAt >= fromDt && e.OccurredAt <= toDt
                  && (!categoryFilterActive
                      || (onlyUncategorized ? !p.CategoryId.HasValue : p.CategoryId == categoryId))
            orderby e.OccurredAt, e.Id
            select new { e, p, c };

        var totalMatched = await query.LongCountAsync(ct);

        var rows = await query.Take(5000).ToListAsync(ct);

        var lines = rows.Select(x => new InventoryLedgerExportLineDto(
            DateOnly.FromDateTime(x.e.OccurredAt),
            x.e.OccurredAt.ToString("HH:mm"),
            (byte)x.e.TransactionType,
            InventoryTransactionLabels.MovementLabel(x.e.TransactionType),
            ProductDisplayName.Choose(x.p.Name, x.p.NameAr),
            x.p.Sku,
            x.p.CategoryId.HasValue
                ? ProductDisplayName.Choose(x.c!.Name, x.c.NameAr)
                : null,
            InventoryTransactionLabels.ReferenceLabel(x.e.ReferenceType, x.e.ReferenceId),
            x.e.QuantityDelta,
            x.e.UnitCost,
            x.e.TotalCost,
            x.e.QuantityAfter,
            x.e.Notes)).ToList();

        return new InventoryReportExportBundleDto(
            dateFrom,
            dateTo,
            branchName,
            totalMatched,
            lines.Count,
            lines);
    }
}
