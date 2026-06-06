using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Purchases.Dtos;
using ASMP.Domain.Common;
using ASMP.Domain.Products;
using ASMP.Domain.Purchases;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Purchases.Queries;

public sealed record GetReorderSuggestionsQuery(long? BranchId) : IQuery<IReadOnlyList<ReorderSuggestionDto>>;

internal sealed class GetReorderSuggestionsQueryHandler(IUnitOfWork uow, IInventoryDataAccess inventory, ICurrentUser user)
    : IQueryHandler<GetReorderSuggestionsQuery, IReadOnlyList<ReorderSuggestionDto>>
{
    public async Task<IReadOnlyList<ReorderSuggestionDto>> HandleAsync(GetReorderSuggestionsQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return [];

        var lowStock = await inventory.ListLowStockAsync(branch.Value, ct);
        if (lowStock.Count == 0) return [];

        var productIds = lowStock.Select(x => x.ProductId).ToList();
        var maxLevels = await uow.Repository<Product>().QueryNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .Select(p => new { p.Id, p.MaxStockLevel })
            .ToDictionaryAsync(x => x.Id, x => x.MaxStockLevel, ct);

        var lastPurchases = await (
            from l in uow.Repository<PurchaseInvoiceLine>().QueryNoTracking()
            join i in uow.Repository<PurchaseInvoice>().QueryNoTracking() on l.InvoiceId equals i.Id
            join s in uow.Repository<Supplier>().QueryNoTracking() on i.SupplierId equals s.Id
            where productIds.Contains(l.ProductId)
                  && i.BranchId == branch.Value
                  && i.Status != PurchaseInvoiceStatus.Draft
                  && i.Status != PurchaseInvoiceStatus.Void
                  && i.Status != PurchaseInvoiceStatus.Returned
            orderby i.PostedAt ?? i.CreatedAt descending
            select new
            {
                l.ProductId,
                l.UnitCost,
                i.SupplierId,
                SupplierName = s.NameAr ?? s.Name,
                i.PostedAt,
                i.CreatedAt,
            })
            .ToListAsync(ct);

        var lastByProduct = lastPurchases
            .GroupBy(x => x.ProductId)
            .ToDictionary(g => g.Key, g => g.First());

        return lowStock.Select(item =>
        {
            maxLevels.TryGetValue(item.ProductId, out var maxLevel);
            var target = maxLevel is > 0 ? maxLevel.Value : item.MinStockLevel;
            var suggested = Math.Max(target - item.QuantityOnHand, 1m);
            lastByProduct.TryGetValue(item.ProductId, out var last);
            return new ReorderSuggestionDto(
                item.ProductId,
                item.Sku,
                item.Name,
                item.QuantityOnHand,
                item.MinStockLevel,
                suggested,
                last?.SupplierId,
                last?.SupplierName,
                last?.UnitCost);
        }).ToList();
    }
}

public sealed record CheckPurchasePriceVarianceRequest(
    long SupplierId,
    IReadOnlyList<PurchasePriceCheckLineDto> Lines);

public sealed record PurchasePriceCheckLineDto(long ProductId, decimal UnitCost);

public sealed record CheckPurchasePriceVarianceQuery(long? BranchId, CheckPurchasePriceVarianceRequest Request)
    : IQuery<IReadOnlyList<PurchasePriceVarianceDto>>;

internal sealed class CheckPurchasePriceVarianceQueryHandler(IUnitOfWork uow, IInventoryDataAccess inventory, ICurrentUser user)
    : IQueryHandler<CheckPurchasePriceVarianceQuery, IReadOnlyList<PurchasePriceVarianceDto>>
{
    private const decimal Threshold = 0.10m;

    public async Task<IReadOnlyList<PurchasePriceVarianceDto>> HandleAsync(CheckPurchasePriceVarianceQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure || query.Request.Lines.Count == 0) return [];

        var productIds = query.Request.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await uow.Repository<Product>().QueryNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .Select(p => new { p.Id, p.Name, p.CostPrice })
            .ToDictionaryAsync(x => x.Id, ct);

        var wacByProduct = new Dictionary<long, decimal>();
        foreach (var pid in productIds)
        {
            var stock = await inventory.GetStockAsync(branch.Value, pid, ct);
            if (stock.HasValue && stock.Value.Wac > 0)
                wacByProduct[pid] = stock.Value.Wac;
        }

        var lastByProductSupplier = await (
            from l in uow.Repository<PurchaseInvoiceLine>().QueryNoTracking()
            join i in uow.Repository<PurchaseInvoice>().QueryNoTracking() on l.InvoiceId equals i.Id
            where productIds.Contains(l.ProductId)
                  && i.SupplierId == query.Request.SupplierId
                  && i.BranchId == branch.Value
                  && i.Status != PurchaseInvoiceStatus.Draft
                  && i.Status != PurchaseInvoiceStatus.Void
                  && i.Status != PurchaseInvoiceStatus.Returned
            orderby i.PostedAt ?? i.CreatedAt descending
            select new { l.ProductId, l.UnitCost })
            .ToListAsync(ct);

        var lastCostByProduct = lastByProductSupplier
            .GroupBy(x => x.ProductId)
            .ToDictionary(g => g.Key, g => g.First().UnitCost);

        var results = new List<PurchasePriceVarianceDto>();
        foreach (var line in query.Request.Lines)
        {
            if (!products.TryGetValue(line.ProductId, out var product)) continue;

            decimal baseline = 0;
            var source = "cost_price";
            if (lastCostByProduct.TryGetValue(line.ProductId, out var lastCost) && lastCost > 0)
            {
                baseline = lastCost;
                source = "last_purchase";
            }
            else if (wacByProduct.TryGetValue(line.ProductId, out var wac) && wac > 0)
            {
                baseline = wac;
                source = "weighted_avg";
            }
            else if (product.CostPrice > 0)
            {
                baseline = product.CostPrice;
            }

            if (baseline <= 0) continue;

            var variance = Math.Abs(line.UnitCost - baseline) / baseline;
            if (variance <= Threshold) continue;

            results.Add(new PurchasePriceVarianceDto(
                line.ProductId,
                product.Name,
                line.UnitCost,
                baseline,
                source,
                Math.Round(variance * 100, 1),
                true));
        }

        return results;
    }
}
