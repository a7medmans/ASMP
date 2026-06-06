using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Inventory.Dtos;
using ASMP.Domain.Common;
using ASMP.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

using ASMP.Domain.Products;

namespace ASMP.Application.Modules.Inventory.Queries;

public sealed record ListStockQuery(PagedRequest Request, long? BranchId, string? Search, int? CategoryId, ProductType? ProductType, string? Brand, bool? LowStockOnly, bool? OutOfStockOnly, long? ProductId)
    : IQuery<Result<PagedResult<StockListItemDto>>>;

internal sealed class ListStockQueryHandler(IInventoryDataAccess data, ICurrentUser user)
    : IQueryHandler<ListStockQuery, Result<PagedResult<StockListItemDto>>>
{
    public async Task<Result<PagedResult<StockListItemDto>>> HandleAsync(ListStockQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;
        var result = await data.ListStockAsync(branch.Value, query.Request, query.Search, query.CategoryId, query.ProductType, query.Brand, query.LowStockOnly, query.OutOfStockOnly, query.ProductId, ct);
        return result;
    }
}

public sealed record ListLedgerQuery(PagedRequest Request, long? BranchId, long? ProductId, InventoryTransactionType? Type, DateOnly? DateFrom, DateOnly? DateTo)
    : IQuery<Result<PagedResult<LedgerListItemDto>>>;

internal sealed class ListLedgerQueryHandler(IInventoryDataAccess data, ICurrentUser user)
    : IQueryHandler<ListLedgerQuery, Result<PagedResult<LedgerListItemDto>>>
{
    public async Task<Result<PagedResult<LedgerListItemDto>>> HandleAsync(ListLedgerQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;
        return await data.ListLedgerAsync(branch.Value, query.Request, query.ProductId, query.Type, query.DateFrom, query.DateTo, ct);
    }
}

public sealed record ListLowStockQuery(long? BranchId) : IQuery<IReadOnlyList<LowStockAlertDto>>;

internal sealed class ListLowStockQueryHandler(IInventoryDataAccess data, ICurrentUser user)
    : IQueryHandler<ListLowStockQuery, IReadOnlyList<LowStockAlertDto>>
{
    public async Task<IReadOnlyList<LowStockAlertDto>> HandleAsync(ListLowStockQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return [];
        return await data.ListLowStockAsync(branch.Value, ct);
    }
}

public sealed record GetInventoryOverviewQuery(long? BranchId) : IQuery<InventoryOverviewDto>;

internal sealed class GetInventoryOverviewQueryHandler(IInventoryDataAccess data, ICurrentUser user)
    : IQueryHandler<GetInventoryOverviewQuery, InventoryOverviewDto>
{
    public async Task<InventoryOverviewDto> HandleAsync(GetInventoryOverviewQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return new InventoryOverviewDto(0, 0, 0, 0, 0);
        return await data.GetOverviewAsync(branch.Value, ct);
    }
}

public sealed record ListAdjustmentsQuery(PagedRequest Request, long? BranchId, AdjustmentStatus? Status, DateOnly? DateFrom, DateOnly? DateTo)
    : IQuery<Result<PagedResult<AdjustmentListItemDto>>>;

internal sealed class ListAdjustmentsQueryHandler(IInventoryDataAccess data, ICurrentUser user)
    : IQueryHandler<ListAdjustmentsQuery, Result<PagedResult<AdjustmentListItemDto>>>
{
    public async Task<Result<PagedResult<AdjustmentListItemDto>>> HandleAsync(ListAdjustmentsQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;
        return await data.ListAdjustmentsAsync(branch.Value, query.Request, query.Status, query.DateFrom, query.DateTo, ct);
    }
}

public sealed record GetAdjustmentByIdQuery(long Id) : IQuery<Result<AdjustmentDetailDto>>;

internal sealed class GetAdjustmentByIdQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetAdjustmentByIdQuery, Result<AdjustmentDetailDto>>
{
    public async Task<Result<AdjustmentDetailDto>> HandleAsync(GetAdjustmentByIdQuery query, CancellationToken ct)
    {
        var adj = await uow.Repository<StockAdjustment>().QueryNoTracking()
            .Include(a => a.Lines)
            .FirstOrDefaultAsync(a => a.Id == query.Id, ct);
        if (adj is null) return Error.NotFound("Adjustment.NotFound", "التسوية غير موجودة");

        var productIds = adj.Lines.Select(l => l.ProductId).ToList();
        var names = await uow.Repository<ASMP.Domain.Products.Product>().QueryNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => ProductDisplayName.Choose(p.Name, p.NameAr), ct);

        return new AdjustmentDetailDto(
            adj.Id, adj.PublicId, adj.AdjustmentNumber, adj.Reason, adj.Status, adj.Notes,
            adj.CreatedAt, adj.PostedAt,
            adj.Lines.Select(l => new AdjustmentLineDto(
                l.Id, l.ProductId, names.GetValueOrDefault(l.ProductId, "—"),
                l.SystemQuantity, l.CountedQuantity, l.CountedQuantity - l.SystemQuantity)).ToList());
    }
}
