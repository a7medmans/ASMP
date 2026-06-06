using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Inventory.Dtos;
using ASMP.Domain.Common;
using ASMP.Application.Modules.Inventory;
using ASMP.Domain.Inventory;
using ASMP.Domain.Products;

namespace ASMP.Application.Modules.Inventory.Queries;

public sealed record ExportInventoryStockQuery(
    long? BranchId,
    string? Search,
    int? CategoryId,
    ProductType? ProductType,
    string? Brand,
    bool? LowStockOnly,
    bool? OutOfStockOnly)
    : IQuery<Result<InventoryExportFileDto>>;

internal sealed class ExportInventoryStockQueryHandler(IInventoryDataAccess data, ICurrentUser user)
    : IQueryHandler<ExportInventoryStockQuery, Result<InventoryExportFileDto>>
{
    public async Task<Result<InventoryExportFileDto>> HandleAsync(ExportInventoryStockQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var req = new PagedRequest { Page = 1, PageSize = 10_000, Search = query.Search };
        var result = await data.ListStockAsync(
            branch.Value, req, query.Search, query.CategoryId, query.ProductType, query.Brand,
            query.LowStockOnly, query.OutOfStockOnly, null, ct);

        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmm");
        return new InventoryExportFileDto(
            InventoryCsvExport.BuildStockCsv(result.Items),
            "text/csv; charset=utf-8",
            $"inventory-stock-{stamp}.csv");
    }
}

public sealed record ExportInventoryLedgerQuery(
    long? BranchId,
    long? ProductId,
    InventoryTransactionType? Type,
    DateOnly? DateFrom,
    DateOnly? DateTo)
    : IQuery<Result<InventoryExportFileDto>>;

internal sealed class ExportInventoryLedgerQueryHandler(IInventoryDataAccess data, ICurrentUser user)
    : IQueryHandler<ExportInventoryLedgerQuery, Result<InventoryExportFileDto>>
{
    public async Task<Result<InventoryExportFileDto>> HandleAsync(ExportInventoryLedgerQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var req = new PagedRequest { Page = 1, PageSize = 10_000 };
        var result = await data.ListLedgerAsync(
            branch.Value, req, query.ProductId, query.Type, query.DateFrom, query.DateTo, ct);

        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmm");
        return new InventoryExportFileDto(
            InventoryCsvExport.BuildLedgerCsv(result.Items),
            "text/csv; charset=utf-8",
            $"inventory-ledger-{stamp}.csv");
    }
}
