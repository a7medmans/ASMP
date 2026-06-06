using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Products.Dtos;
using ASMP.Application.Modules.Products.Mappings;
using ASMP.Domain.Common;
using ASMP.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Products.Queries;

public sealed record ListCategoriesQuery : IQuery<IReadOnlyList<CategoryDto>>;

internal sealed class ListCategoriesQueryHandler(IInventoryDataAccess data)
    : IQueryHandler<ListCategoriesQuery, IReadOnlyList<CategoryDto>>
{
    public Task<IReadOnlyList<CategoryDto>> HandleAsync(ListCategoriesQuery query, CancellationToken ct) =>
        data.ListCategoriesAsync(ct);
}

public sealed record ListBrandsQuery(string? Search) : IQuery<IReadOnlyList<BrandDto>>;

internal sealed class ListBrandsQueryHandler(IInventoryDataAccess data)
    : IQueryHandler<ListBrandsQuery, IReadOnlyList<BrandDto>>
{
    public Task<IReadOnlyList<BrandDto>> HandleAsync(ListBrandsQuery query, CancellationToken ct) =>
        data.ListBrandsAsync(query.Search, ct);
}

public sealed record ListProductsQuery(PagedRequest Request, int? CategoryId, ProductType? ProductType, string? Brand, long? BranchId)
    : IQuery<PagedResult<ProductListItemDto>>;

internal sealed class ListProductsQueryHandler(IUnitOfWork uow, IInventoryDataAccess data, ICurrentUser user)
    : IQueryHandler<ListProductsQuery, PagedResult<ProductListItemDto>>
{
    public async Task<PagedResult<ProductListItemDto>> HandleAsync(ListProductsQuery query, CancellationToken ct)
    {
        var branchResult = BranchResolver.Resolve(user, query.BranchId);
        long? branchId = branchResult.IsSuccess ? branchResult.Value : null;

        var request = query.Request;
        var q = uow.Repository<Product>().QueryNoTracking();

        if (query.CategoryId.HasValue)
            q = q.Where(p => p.CategoryId == query.CategoryId.Value);
        if (query.ProductType.HasValue)
            q = q.Where(p => p.ProductType == query.ProductType.Value);
        if (!string.IsNullOrWhiteSpace(query.Brand))
            q = q.Where(p => p.Brand != null && p.Brand == query.Brand.Trim());

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var s = request.Search.Trim();
            q = q.Where(p =>
                EF.Functions.Like(p.Name, $"%{s}%") ||
                EF.Functions.Like(p.Sku, $"%{s}%") ||
                (p.Barcode != null && EF.Functions.Like(p.Barcode, $"%{s}%")) ||
                (p.NameAr != null && EF.Functions.Like(p.NameAr, $"%{s}%")) ||
                (p.Brand != null && EF.Functions.Like(p.Brand, $"%{s}%")));
        }

        var total = await q.LongCountAsync(ct);
        var products = await q.Include(p => p.Category)
            .OrderBy(p => p.Name)
            .Skip(request.Skip).Take(request.SafePageSize)
            .Select(p => new
            {
                p.Id, p.PublicId, p.Sku, p.Barcode, p.Name, p.NameAr, p.CategoryId,
                CatName = p.Category != null ? (p.Category.NameAr ?? p.Category.Name) : null,
                p.Brand,
                p.ProductType, p.SellPrice, p.MinStockLevel, p.IsActive, p.IsStockTracked,
            })
            .ToListAsync(ct);

        Dictionary<long, decimal> stockMap = [];
        if (branchId.HasValue)
            stockMap = await data.GetStockQuantitiesAsync(branchId.Value, products.Select(p => p.Id), ct);

        var items = products.Select(p =>
        {
            stockMap.TryGetValue(p.Id, out var qty);
            var hasQty = stockMap.ContainsKey(p.Id);
            var quantity = hasQty ? (decimal?)qty : null;
            var belowMin = hasQty && p.IsStockTracked && qty < p.MinStockLevel;
            return new ProductListItemDto(
                p.Id, p.PublicId, p.Sku, p.Barcode, p.Name, p.NameAr,
                p.CategoryId, p.CatName, p.Brand, p.ProductType, p.SellPrice, p.MinStockLevel,
                p.IsActive, p.IsStockTracked, quantity, belowMin);
        }).ToList();

        return new PagedResult<ProductListItemDto>(items, request.SafePage, request.SafePageSize, total);
    }
}

public sealed record LookupProductsQuery(string Query, int Limit = 10, long? BranchId = null)
    : IQuery<IReadOnlyList<ProductLookupItemDto>>;

internal sealed class LookupProductsQueryHandler(IUnitOfWork uow, IInventoryDataAccess data, ICurrentUser user)
    : IQueryHandler<LookupProductsQuery, IReadOnlyList<ProductLookupItemDto>>
{
    public async Task<IReadOnlyList<ProductLookupItemDto>> HandleAsync(LookupProductsQuery query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query.Query)) return [];
        var s = query.Query.Trim();
        var limit = query.Limit is < 1 or > 50 ? 10 : query.Limit;

        var products = await uow.Repository<Product>().QueryNoTracking()
            .Where(p => p.IsActive &&
                (EF.Functions.Like(p.Name, $"%{s}%") || EF.Functions.Like(p.Sku, $"%{s}%") ||
                 (p.Barcode != null && EF.Functions.Like(p.Barcode, $"%{s}%")) ||
                 (p.NameAr != null && EF.Functions.Like(p.NameAr, $"%{s}%"))))
            .OrderBy(p => p.Name).Take(limit)
            .Select(p => new { p.Id, p.Sku, p.Barcode, p.Name, p.NameAr, p.SellPrice })
            .ToListAsync(ct);

        var branchResult = BranchResolver.Resolve(user, query.BranchId);
        Dictionary<long, decimal> stockMap = [];
        if (branchResult.IsSuccess)
            stockMap = await data.GetStockQuantitiesAsync(branchResult.Value, products.Select(p => p.Id), ct);

        return products.Select(p =>
        {
            stockMap.TryGetValue(p.Id, out var qty);
            var quantity = stockMap.ContainsKey(p.Id) ? (decimal?)qty : null;
            return new ProductLookupItemDto(p.Id, p.Sku, p.Barcode, p.Name, p.NameAr, p.SellPrice, quantity);
        }).ToList();
    }
}

public sealed record GetProductByBarcodeQuery(string Barcode) : IQuery<Result<ProductDetailDto>>;

internal sealed class GetProductByBarcodeQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetProductByBarcodeQuery, Result<ProductDetailDto>>
{
    public async Task<Result<ProductDetailDto>> HandleAsync(GetProductByBarcodeQuery query, CancellationToken ct)
    {
        var code = query.Barcode.Trim();
        var product = await uow.Repository<Product>().QueryNoTracking()
            .Include(p => p.Barcodes)
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Barcode == code || p.Barcodes.Any(b => b.Barcode == code), ct);

        return product is null
            ? Error.NotFound("Product.NotFound", "لم يُعثر على منتج بهذا الباركود")
            : ProductMapper.ToDetail(product, product.Category != null ? (product.Category.NameAr ?? product.Category.Name) : null);
    }
}

public sealed record GetProductByIdQuery(long Id) : IQuery<Result<ProductDetailDto>>;

internal sealed class GetProductByIdQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetProductByIdQuery, Result<ProductDetailDto>>
{
    public async Task<Result<ProductDetailDto>> HandleAsync(GetProductByIdQuery query, CancellationToken ct)
    {
        var product = await uow.Repository<Product>().QueryNoTracking()
            .Include(p => p.Barcodes)
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == query.Id, ct);
        return product is null
            ? Error.NotFound("Product.NotFound", "المنتج غير موجود")
            : ProductMapper.ToDetail(product, product.Category != null ? (product.Category.NameAr ?? product.Category.Name) : null);
    }
}

public sealed record GetProductStatsQuery(long? BranchId) : IQuery<InventoryStatsDto>;

internal sealed class GetProductStatsQueryHandler(IUnitOfWork uow, IInventoryDataAccess data, ICurrentUser user)
    : IQueryHandler<GetProductStatsQuery, InventoryStatsDto>
{
    public async Task<InventoryStatsDto> HandleAsync(GetProductStatsQuery query, CancellationToken ct)
    {
        var total = await uow.Repository<Product>().QueryNoTracking().LongCountAsync(ct);
        var active = await uow.Repository<Product>().QueryNoTracking().CountAsync(p => p.IsActive, ct);

        var branchResult = BranchResolver.Resolve(user, query.BranchId);
        if (branchResult.IsFailure)
            return new InventoryStatsDto((int)total, active, 0, 0);

        var overview = await data.GetOverviewAsync(branchResult.Value, ct);
        return new InventoryStatsDto((int)total, active, overview.LowStockCount, overview.TotalValue);
    }
}
