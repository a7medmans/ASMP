using ASMP.Api.Extensions;
using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Inventory.Commands;
using ASMP.Application.Modules.Inventory.Dtos;
using ASMP.Application.Modules.Inventory.Queries;
using ASMP.Domain.Inventory;
using Microsoft.AspNetCore.Mvc;

namespace ASMP.Api.Endpoints;

internal static class InventoryEndpoints
{
    public static RouteGroupBuilder MapInventoryEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/inventory").WithTags("Inventory").RequireAuthorization();

        g.MapGet("/stock", async (
                HttpContext ctx, int? page, int? pageSize, string? search, int? categoryId,
                byte? productType, string? brand, bool? lowStock, bool? outOfStock, long? productId,
                long? branchId, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20, Search = search };
            ASMP.Domain.Products.ProductType? type = productType.HasValue ? (ASMP.Domain.Products.ProductType)productType.Value : null;
            var result = await dispatcher.QueryAsync(new ListStockQuery(req, branchId, search, categoryId, type, brand, lowStock, outOfStock, productId), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            return result.Value!.ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.InventoryRead}");

        g.MapGet("/adjustments", async (
                HttpContext ctx, int? page, int? pageSize, long? branchId, byte? status,
                DateOnly? dateFrom, DateOnly? dateTo, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20 };
            AdjustmentStatus? adjStatus = status.HasValue ? (AdjustmentStatus)status.Value : null;
            var result = await dispatcher.QueryAsync(new ListAdjustmentsQuery(req, branchId, adjStatus, dateFrom, dateTo), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            return result.Value!.ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.InventoryRead}");

        g.MapGet("/ledger", async (
                HttpContext ctx, int? page, int? pageSize, long? branchId, long? productId,
                byte? transactionType, DateOnly? dateFrom, DateOnly? dateTo, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20 };
            InventoryTransactionType? type = transactionType.HasValue ? (InventoryTransactionType)transactionType.Value : null;
            var result = await dispatcher.QueryAsync(new ListLedgerQuery(req, branchId, productId, type, dateFrom, dateTo), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            return result.Value!.ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.InventoryRead}");

        g.MapGet("/alerts/low-stock", async (HttpContext ctx, long? branchId, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var items = await dispatcher.QueryAsync(new ListLowStockQuery(branchId), ct);
            return items.ToApiOk(ctx);
        }).RequireAuthorization($"perm:{Permissions.InventoryRead}");

        g.MapGet("/overview", async (HttpContext ctx, long? branchId, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var overview = await dispatcher.QueryAsync(new GetInventoryOverviewQuery(branchId), ct);
            return overview.ToApiOk(ctx);
        }).RequireAuthorization($"perm:{Permissions.InventoryRead}");

        g.MapGet("/stock/export", async (
                HttpContext ctx, string? search, int? categoryId, byte? productType, string? brand,
                bool? lowStock, bool? outOfStock, long? branchId, IDispatcher dispatcher, CancellationToken ct) =>
        {
            ASMP.Domain.Products.ProductType? type = productType.HasValue ? (ASMP.Domain.Products.ProductType)productType.Value : null;
            var result = await dispatcher.QueryAsync(
                new ExportInventoryStockQuery(branchId, search, categoryId, type, brand, lowStock, outOfStock), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            var file = result.Value!;
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization($"perm:{Permissions.InventoryRead}");

        g.MapGet("/ledger/export", async (
                HttpContext ctx, long? branchId, long? productId, byte? transactionType,
                DateOnly? dateFrom, DateOnly? dateTo, IDispatcher dispatcher, CancellationToken ct) =>
        {
            InventoryTransactionType? type = transactionType.HasValue ? (InventoryTransactionType)transactionType.Value : null;
            var result = await dispatcher.QueryAsync(
                new ExportInventoryLedgerQuery(branchId, productId, type, dateFrom, dateTo), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            var file = result.Value!;
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization($"perm:{Permissions.InventoryRead}");

        g.MapPost("/movements/purchase", async (
                HttpContext ctx, [FromBody] PurchaseReceiptRequest req, long? branchId,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(new PostPurchaseReceiptCommand(req, branchId, cu.UserId.Value), ct);
            return result.ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.InventoryWrite}");

        g.MapPost("/movements/sale", async (
                HttpContext ctx, [FromBody] SaleIssueRequest req, long? branchId,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(new PostSaleIssueCommand(req, branchId, cu.UserId.Value), ct);
            return result.ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.InventoryWrite}");

        g.MapPost("/adjustments", async (
                HttpContext ctx, [FromBody] CreateAdjustmentRequest req, long? branchId,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(new CreateStockAdjustmentCommand(req, branchId, cu.UserId.Value), ct);
            return result.ToApiCreated(ctx, "");
        }).RequireAuthorization($"perm:{Permissions.InventoryWrite}");

        g.MapGet("/adjustments/{id:long}", async (HttpContext ctx, long id, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetAdjustmentByIdQuery(id), ct)).ToApiResult(ctx))
        .RequireAuthorization($"perm:{Permissions.InventoryRead}");

        g.MapPost("/adjustments/{id:long}/post", async (HttpContext ctx, long id, ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(new PostStockAdjustmentCommand(id, cu.UserId.Value), ct);
            return result.ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.InventoryWrite}");

        g.MapPost("/adjustments/{id:long}/cancel", async (HttpContext ctx, long id, ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(new CancelStockAdjustmentCommand(id, cu.UserId.Value), ct);
            return result.ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.InventoryWrite}");

        return g;
    }
}
