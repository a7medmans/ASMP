using ASMP.Application.Common;
using ASMP.Application.Modules.Inventory.Dtos;
using ASMP.Application.Modules.Products.Dtos;
using ASMP.Domain.Inventory;

using ASMP.Domain.Products;

namespace ASMP.Application.Abstractions.Persistence;

public interface IInventoryDataAccess
{
    Task<IReadOnlyList<CategoryDto>> ListCategoriesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<BrandDto>> ListBrandsAsync(string? search, CancellationToken ct = default);
    Task<bool> BrandNameExistsAsync(string name, int? excludeId, CancellationToken ct = default);
    Task AddBrandAsync(ASMP.Domain.Products.ProductBrand brand, CancellationToken ct = default);
    Task<ASMP.Domain.Products.ProductBrand?> GetBrandByNameAsync(string name, CancellationToken ct = default);
    Task<bool> CategoryCodeExistsAsync(string code, int? excludeId, CancellationToken ct = default);
    Task AddCategoryAsync(ASMP.Domain.Products.Category category, CancellationToken ct = default);
    Task<ASMP.Domain.Products.Category?> GetCategoryAsync(int id, CancellationToken ct = default);
    void UpdateCategory(ASMP.Domain.Products.Category category);

    Task<Dictionary<long, decimal>> GetStockQuantitiesAsync(long branchId, IEnumerable<long> productIds, CancellationToken ct = default);

    Task<(decimal Quantity, decimal Wac)?> GetStockAsync(long branchId, long productId, CancellationToken ct = default);

    Task<PagedResult<StockListItemDto>> ListStockAsync(long branchId, PagedRequest request, string? search, int? categoryId, ProductType? productType, string? brand, bool? lowStockOnly, bool? outOfStockOnly, long? productId, CancellationToken ct = default);

    Task<PagedResult<LedgerListItemDto>> ListLedgerAsync(long branchId, PagedRequest request, long? productId, InventoryTransactionType? type, DateOnly? dateFrom, DateOnly? dateTo, CancellationToken ct = default);

    Task<PagedResult<AdjustmentListItemDto>> ListAdjustmentsAsync(long branchId, PagedRequest request, AdjustmentStatus? status, DateOnly? dateFrom, DateOnly? dateTo, CancellationToken ct = default);

    Task<IReadOnlyList<LowStockAlertDto>> ListLowStockAsync(long branchId, CancellationToken ct = default);

    Task<InventoryOverviewDto> GetOverviewAsync(long branchId, CancellationToken ct = default);

    Task<string> NextAdjustmentNumberAsync(long branchId, CancellationToken ct = default);
}
