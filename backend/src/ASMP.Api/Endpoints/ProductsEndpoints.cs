using ASMP.Api.Extensions;
using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Products.Commands;
using ASMP.Application.Modules.Products.Dtos;
using ASMP.Application.Modules.Products.Queries;
using Microsoft.AspNetCore.Mvc;

namespace ASMP.Api.Endpoints;

internal static class ProductsEndpoints
{
    public static RouteGroupBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/products").WithTags("Products").RequireAuthorization();

        g.MapGet("/categories", async (HttpContext ctx, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var items = await dispatcher.QueryAsync(new ListCategoriesQuery(), ct);
            return items.ToApiOk(ctx);
        }).RequireAuthorization($"perm:{Permissions.InventoryRead}");

        g.MapGet("/brands", async (HttpContext ctx, string? q, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var items = await dispatcher.QueryAsync(new ListBrandsQuery(q), ct);
            return items.ToApiOk(ctx);
        }).RequireAuthorization($"perm:{Permissions.InventoryRead}");

        g.MapPost("/brands", async (HttpContext ctx, [FromBody] CreateBrandRequest req, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.SendAsync(new CreateBrandCommand(req), ct)).ToApiCreated(ctx, ""))
        .RequireAuthorization($"perm:{Permissions.InventoryWrite}");

        g.MapPost("/categories", async (HttpContext ctx, [FromBody] CreateCategoryRequest req, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.SendAsync(new CreateCategoryCommand(req), ct)).ToApiCreated(ctx, ""))
        .RequireAuthorization($"perm:{Permissions.InventoryWrite}");

        g.MapPut("/categories/{id:int}", async (HttpContext ctx, int id, [FromBody] UpdateCategoryRequest req, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.SendAsync(new UpdateCategoryCommand(id, req), ct)).ToApiResult(ctx))
        .RequireAuthorization($"perm:{Permissions.InventoryWrite}");

        g.MapGet("", async (
                HttpContext ctx, int? page, int? pageSize, string? search, int? categoryId,
                byte? productType, string? brand, long? branchId, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20, Search = search };
            Domain.Products.ProductType? type = productType.HasValue ? (Domain.Products.ProductType)productType.Value : null;
            var result = await dispatcher.QueryAsync(new ListProductsQuery(req, categoryId, type, brand, branchId), ct);
            return result.ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.InventoryRead}");

        g.MapGet("/lookup", async (HttpContext ctx, string q, int? limit, long? branchId, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var items = await dispatcher.QueryAsync(new LookupProductsQuery(q, limit ?? 10, branchId), ct);
            return items.ToApiOk(ctx);
        }).RequireAuthorization($"perm:{Permissions.InventoryRead}");

        g.MapGet("/by-barcode", async (HttpContext ctx, string barcode, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetProductByBarcodeQuery(barcode), ct)).ToApiResult(ctx))
        .RequireAuthorization($"perm:{Permissions.InventoryRead}");

        g.MapGet("/stats", async (HttpContext ctx, long? branchId, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var stats = await dispatcher.QueryAsync(new GetProductStatsQuery(branchId), ct);
            return stats.ToApiOk(ctx);
        }).RequireAuthorization($"perm:{Permissions.InventoryRead}");

        g.MapGet("/{id:long}", async (HttpContext ctx, long id, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetProductByIdQuery(id), ct)).ToApiResult(ctx))
        .RequireAuthorization($"perm:{Permissions.InventoryRead}");

        g.MapPost("", async (HttpContext ctx, [FromBody] CreateProductRequest req, ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new CreateProductCommand(req, cu.UserId), ct);
            return result.ToApiCreated(ctx, $"/api/v{ctx.GetRequestedApiVersion()?.MajorVersion ?? 1}/products/{result.Value?.Id}");
        }).RequireAuthorization($"perm:{Permissions.InventoryWrite}");

        g.MapPut("/{id:long}", async (HttpContext ctx, long id, [FromBody] UpdateProductRequest req, ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.SendAsync(new UpdateProductCommand(id, req, cu.UserId), ct)).ToApiResult(ctx))
        .RequireAuthorization($"perm:{Permissions.InventoryWrite}");

        g.MapDelete("/{id:long}", async (HttpContext ctx, long id, ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.SendAsync(new DeleteProductCommand(id, cu.UserId), ct)).ToApiResult(ctx))
        .RequireAuthorization($"perm:{Permissions.InventoryWrite}");

        g.MapPost("/{id:long}/barcodes", async (HttpContext ctx, long id, [FromBody] AddBarcodeRequest req, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.SendAsync(new AddProductBarcodeCommand(id, req), ct)).ToApiCreated(ctx, ""))
        .RequireAuthorization($"perm:{Permissions.InventoryWrite}");

        return g;
    }
}
