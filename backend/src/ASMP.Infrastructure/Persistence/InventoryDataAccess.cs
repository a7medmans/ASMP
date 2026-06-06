using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Common;
using ASMP.Application.Modules.Inventory.Dtos;
using ASMP.Application.Modules.Products.Dtos;
using ASMP.Domain.Inventory;
using ASMP.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Persistence;

internal sealed class InventoryDataAccess(AsmpDbContext db) : IInventoryDataAccess
{
    public async Task<IReadOnlyList<CategoryDto>> ListCategoriesAsync(CancellationToken ct = default) =>
        await db.Categories.AsNoTracking()
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Code, c.Name, c.NameAr, c.ParentId, c.IsActive, c.SortOrder))
            .ToListAsync(ct);

    public Task<bool> CategoryCodeExistsAsync(string code, int? excludeId, CancellationToken ct = default) =>
        db.Categories.AnyAsync(c => c.Code == code && (!excludeId.HasValue || c.Id != excludeId.Value), ct);

    public async Task AddCategoryAsync(Category category, CancellationToken ct = default)
    {
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);
    }

    public Task<Category?> GetCategoryAsync(int id, CancellationToken ct = default) =>
        db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct);

    public void UpdateCategory(Category category) => db.Categories.Update(category);

    public async Task<IReadOnlyList<BrandDto>> ListBrandsAsync(string? search, CancellationToken ct = default)
    {
        var q = db.ProductBrands.AsNoTracking().Where(b => b.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(b =>
                EF.Functions.Like(b.Name, $"%{term}%") ||
                (b.NameAr != null && EF.Functions.Like(b.NameAr, $"%{term}%")));
        }

        return await q.OrderBy(b => b.SortOrder).ThenBy(b => b.Name)
            .Select(b => new BrandDto(b.Id, b.Code, b.Name, b.NameAr, b.IsActive, b.SortOrder))
            .ToListAsync(ct);
    }

    public Task<bool> BrandNameExistsAsync(string name, int? excludeId, CancellationToken ct = default)
    {
        var normalized = name.Trim().ToUpperInvariant();
        return db.ProductBrands.AnyAsync(
            b => b.Name.ToUpper() == normalized && (!excludeId.HasValue || b.Id != excludeId.Value), ct);
    }

    public async Task AddBrandAsync(ProductBrand brand, CancellationToken ct = default)
    {
        db.ProductBrands.Add(brand);
        await db.SaveChangesAsync(ct);
    }

    public Task<ProductBrand?> GetBrandByNameAsync(string name, CancellationToken ct = default) =>
        db.ProductBrands.FirstOrDefaultAsync(b => b.Name.ToUpper() == name.Trim().ToUpper(), ct);

    public async Task<(decimal Quantity, decimal Wac)?> GetStockAsync(long branchId, long productId, CancellationToken ct = default)
    {
        var s = await db.InventoryStocks.AsNoTracking()
            .FirstOrDefaultAsync(x => x.BranchId == branchId && x.ProductId == productId, ct);
        return s is null ? null : (s.QuantityOnHand, s.WeightedAvgCost);
    }

    public async Task<Dictionary<long, decimal>> GetStockQuantitiesAsync(long branchId, IEnumerable<long> productIds, CancellationToken ct = default)
    {
        var ids = productIds.ToList();
        if (ids.Count == 0) return [];
        return await db.InventoryStocks.AsNoTracking()
            .Where(s => s.BranchId == branchId && ids.Contains(s.ProductId))
            .ToDictionaryAsync(s => s.ProductId, s => s.QuantityOnHand, ct);
    }

    public async Task<PagedResult<StockListItemDto>> ListStockAsync(
        long branchId, PagedRequest request, string? search, int? categoryId, ProductType? productType, string? brand, bool? lowStockOnly, bool? outOfStockOnly, long? productId, CancellationToken ct = default)
    {
        var q = from s in db.InventoryStocks.AsNoTracking()
                join p in db.Products.AsNoTracking() on s.ProductId equals p.Id
                where s.BranchId == branchId && !p.IsDeleted && p.IsStockTracked
                select new { s, p, CatName = p.Category != null ? (p.Category.NameAr ?? p.Category.Name) : null };

        if (categoryId.HasValue)
            q = q.Where(x => x.p.CategoryId == categoryId.Value);
        if (productType.HasValue)
            q = q.Where(x => x.p.ProductType == productType.Value);
        if (productId.HasValue)
            q = q.Where(x => x.p.Id == productId.Value);
        if (!string.IsNullOrWhiteSpace(brand))
        {
            var brandTerm = brand.Trim();
            q = q.Where(x => x.p.Brand != null && x.p.Brand == brandTerm);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(x =>
                EF.Functions.Like(x.p.Name, $"%{term}%") ||
                EF.Functions.Like(x.p.Sku, $"%{term}%") ||
                (x.p.Barcode != null && EF.Functions.Like(x.p.Barcode, $"%{term}%")) ||
                (x.p.Brand != null && EF.Functions.Like(x.p.Brand, $"%{term}%")) ||
                (x.p.NameAr != null && EF.Functions.Like(x.p.NameAr, $"%{term}%")));
        }
        if (outOfStockOnly == true)
            q = q.Where(x => x.s.QuantityOnHand == 0);
        else if (lowStockOnly == true)
            q = q.Where(x => x.s.QuantityOnHand < x.p.MinStockLevel && x.s.QuantityOnHand > 0);

        var total = await q.LongCountAsync(ct);
        var rawItems = await q.OrderBy(x => x.p.Name)
            .Skip(request.Skip).Take(request.SafePageSize)
            .Select(x => new
            {
                x.p.Id,
                x.p.Sku,
                Name = x.p.Name,
                NameAr = x.p.NameAr,
                x.p.Barcode,
                x.p.Brand,
                x.CatName,
                x.p.ProductType,
                x.s.QuantityOnHand,
                x.s.ReservedQuantity,
                x.s.WeightedAvgCost,
                x.p.MinStockLevel
            })
            .ToListAsync(ct);

        var items = rawItems.Select(x => new StockListItemDto(
            x.Id,
            x.Sku,
            ProductDisplayName.Choose(x.Name, x.NameAr),
            x.Barcode,
            x.Brand,
            x.CatName,
            x.ProductType,
            x.QuantityOnHand,
            x.QuantityOnHand - x.ReservedQuantity,
            x.WeightedAvgCost,
            x.MinStockLevel,
            x.QuantityOnHand < x.MinStockLevel,
            x.QuantityOnHand * x.WeightedAvgCost
        )).ToList();

        return new PagedResult<StockListItemDto>(items, request.SafePage, request.SafePageSize, total);
    }

    public async Task<PagedResult<LedgerListItemDto>> ListLedgerAsync(
        long branchId, PagedRequest request, long? productId, InventoryTransactionType? type, DateOnly? dateFrom, DateOnly? dateTo, CancellationToken ct = default)
    {
        var q = from l in db.InventoryLedger.AsNoTracking()
                join p in db.Products.AsNoTracking() on l.ProductId equals p.Id
                where l.BranchId == branchId
                select new { l, p };

        if (productId.HasValue) q = q.Where(x => x.l.ProductId == productId.Value);
        if (type.HasValue) q = q.Where(x => x.l.TransactionType == type.Value);
        if (dateFrom.HasValue)
        {
            var from = dateFrom.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            q = q.Where(x => x.l.OccurredAt >= from);
        }
        if (dateTo.HasValue)
        {
            var toExclusive = dateTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            q = q.Where(x => x.l.OccurredAt < toExclusive);
        }

        var total = await q.LongCountAsync(ct);
        var rawItems = await q.OrderByDescending(x => x.l.OccurredAt)
            .Skip(request.Skip).Take(request.SafePageSize)
            .Select(x => new
            {
                x.l.Id,
                x.l.ProductId,
                Name = x.p.Name,
                NameAr = x.p.NameAr,
                x.p.Sku,
                x.l.TransactionType,
                x.l.ReferenceType,
                x.l.ReferenceId,
                x.l.QuantityDelta,
                x.l.UnitCost,
                x.l.QuantityAfter,
                x.l.WacAfter,
                x.l.OccurredAt,
                x.l.Notes
            })
            .ToListAsync(ct);

        var items = rawItems.Select(x => new LedgerListItemDto(
            x.Id,
            x.ProductId,
            ProductDisplayName.Choose(x.Name, x.NameAr),
            x.Sku,
            x.TransactionType,
            x.ReferenceType,
            x.ReferenceId,
            x.QuantityDelta,
            x.UnitCost,
            x.QuantityAfter,
            x.WacAfter,
            x.OccurredAt,
            x.Notes
        )).ToList();

        return new PagedResult<LedgerListItemDto>(items, request.SafePage, request.SafePageSize, total);
    }

    public async Task<PagedResult<AdjustmentListItemDto>> ListAdjustmentsAsync(
        long branchId, PagedRequest request, AdjustmentStatus? status, DateOnly? dateFrom, DateOnly? dateTo, CancellationToken ct = default)
    {
        var q = db.StockAdjustments.AsNoTracking()
            .Where(a => a.BranchId == branchId);

        if (status.HasValue)
            q = q.Where(a => a.Status == status.Value);
        if (dateFrom.HasValue)
        {
            var from = dateFrom.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            q = q.Where(a => a.CreatedAt >= from);
        }
        if (dateTo.HasValue)
        {
            var toExclusive = dateTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            q = q.Where(a => a.CreatedAt < toExclusive);
        }

        var total = await q.LongCountAsync(ct);
        var items = await q.OrderByDescending(a => a.CreatedAt)
            .Skip(request.Skip).Take(request.SafePageSize)
            .Select(a => new AdjustmentListItemDto(
                a.Id,
                a.PublicId,
                a.AdjustmentNumber,
                a.Reason,
                a.Status,
                a.Notes,
                a.CreatedAt,
                a.PostedAt,
                a.Lines.Count,
                a.Lines.Sum(l => l.CountedQuantity - l.SystemQuantity)))
            .ToListAsync(ct);

        return new PagedResult<AdjustmentListItemDto>(items, request.SafePage, request.SafePageSize, total);
    }

    public async Task<IReadOnlyList<LowStockAlertDto>> ListLowStockAsync(long branchId, CancellationToken ct = default) =>
        (await (
            from s in db.InventoryStocks.AsNoTracking()
            join p in db.Products.AsNoTracking() on s.ProductId equals p.Id
            where s.BranchId == branchId && !p.IsDeleted && p.IsActive && p.IsStockTracked
                  && s.QuantityOnHand < p.MinStockLevel
            orderby s.QuantityOnHand
            select new
            {
                p.Id,
                p.Sku,
                Name = p.Name,
                NameAr = p.NameAr,
                s.QuantityOnHand,
                p.MinStockLevel
            }
        ).Take(100).ToListAsync(ct)).Select(x =>
            new LowStockAlertDto(
                x.Id,
                x.Sku,
                ProductDisplayName.Choose(x.Name, x.NameAr),
                x.QuantityOnHand,
                x.MinStockLevel,
                x.MinStockLevel - x.QuantityOnHand
            )
        ).ToList();

    public async Task<InventoryOverviewDto> GetOverviewAsync(long branchId, CancellationToken ct = default)
    {
        var stocks = await (
            from s in db.InventoryStocks.AsNoTracking()
            join p in db.Products.AsNoTracking() on s.ProductId equals p.Id
            where s.BranchId == branchId && !p.IsDeleted && p.IsStockTracked
            select new { s.QuantityOnHand, s.WeightedAvgCost, p.MinStockLevel }
        ).ToListAsync(ct);

        return new InventoryOverviewDto(
            stocks.Count,
            stocks.Sum(x => x.QuantityOnHand),
            stocks.Sum(x => x.QuantityOnHand * x.WeightedAvgCost),
            stocks.Count(x => x.QuantityOnHand < x.MinStockLevel),
            stocks.Count(x => x.QuantityOnHand == 0));
    }

    public async Task<string> NextAdjustmentNumberAsync(long branchId, CancellationToken ct = default)
    {
        var count = await db.StockAdjustments.CountAsync(a => a.BranchId == branchId, ct);
        return $"ADJ-{DateTime.UtcNow:yyyyMMdd}-{count + 1:D4}";
    }
}
