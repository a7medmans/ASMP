using ASMP.Api.Extensions;
using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Auth;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Modules.Reports.Queries;
using ASMP.Domain.Common;

namespace ASMP.Api.Endpoints;

internal static class ReportsEndpoints
{
    public static RouteGroupBuilder MapReportsEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/reports").WithTags("Reports").RequireAuthorization();

        g.MapGet("/dashboard", async (
                HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetDashboardKpisQuery(branchId, from, to), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/sales", async (
                HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to,
                int? categoryId, bool? onlyUncategorized, string? groupBy, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetSalesAnalyticsQuery(branchId, from, to, categoryId, onlyUncategorized == true, groupBy), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/purchases", async (
                HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to,
                long? supplierId, int? categoryId, bool? onlyUncategorized, string? groupBy,
                IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(
                new GetPurchaseAnalyticsQuery(
                    branchId, from, to, supplierId, categoryId, onlyUncategorized == true, groupBy),
                ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/product-categories", async (HttpContext ctx, IDispatcher d, CancellationToken ct) =>
        {
            var items = await d.QueryAsync(new GetReportProductCategoriesQuery(), ct);
            return items.ToApiOk(ctx);
        }).RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/product-category-coverage", async (HttpContext ctx, IDispatcher d, CancellationToken ct) =>
        {
            var stats = await d.QueryAsync(new GetProductCategoryCoverageQuery(), ct);
            return stats.ToApiOk(ctx);
        }).RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/inventory", async (
                HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to,
                int? categoryId, bool? onlyUncategorized, string? groupBy, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(
                new GetInventoryAnalyticsQuery(branchId, from, to, categoryId, onlyUncategorized == true, groupBy),
                ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/financial", async (
                HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to, string? groupBy, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetFinancialAnalyticsQuery(branchId, from, to, groupBy), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/technicians", async (HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetTechnicianPerformanceQuery(branchId, from, to), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/branches", async (HttpContext ctx, DateOnly? from, DateOnly? to, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetBranchAnalyticsQuery(from, to), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/product-report", async (
                HttpContext ctx, long productId, long? branchId, DateOnly? from, DateOnly? to,
                string? groupBy, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetProductSalesReportQuery(productId, branchId, from, to, groupBy), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/products/{productId:long}", async (
                HttpContext ctx, long productId, long? branchId, DateOnly? from, DateOnly? to,
                string? groupBy, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetProductSalesReportQuery(productId, branchId, from, to, groupBy), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/export/product-report", async (
                HttpContext ctx, long productId, long? branchId, DateOnly? from, DateOnly? to,
                string? groupBy, string? format, IDispatcher d, CancellationToken ct) =>
        {
            var result = await d.QueryAsync(
                new ExportProductReportQuery(productId, branchId, from, to, groupBy, format ?? "xlsx"), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            var file = result.Value!;
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/export/product/{productId:long}", async (
                HttpContext ctx, long productId, long? branchId, DateOnly? from, DateOnly? to,
                string? groupBy, string? format, IDispatcher d, CancellationToken ct) =>
        {
            var result = await d.QueryAsync(
                new ExportProductReportQuery(productId, branchId, from, to, groupBy, format ?? "xlsx"), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            var file = result.Value!;
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/export/sales", async (
                HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to,
                int? categoryId, bool? onlyUncategorized, string? groupBy,
                string? format, IDispatcher d, CancellationToken ct) =>
        {
            var result = await d.QueryAsync(
                new ExportSalesReportQuery(
                    branchId, from, to, categoryId, onlyUncategorized == true, groupBy, format ?? "csv"), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            var file = result.Value!;
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/export/inventory", async (
                HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to,
                int? categoryId, bool? onlyUncategorized, string? groupBy,
                string? format, IDispatcher d, CancellationToken ct) =>
        {
            var result = await d.QueryAsync(
                new ExportInventoryReportQuery(
                    branchId, from, to, categoryId, onlyUncategorized == true, groupBy, format ?? "csv"),
                ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            var file = result.Value!;
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/export/purchases", async (
                HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to,
                long? supplierId, int? categoryId, bool? onlyUncategorized, string? groupBy,
                string? format, IDispatcher d, CancellationToken ct) =>
        {
            var result = await d.QueryAsync(
                new ExportPurchaseReportQuery(
                    branchId, from, to, supplierId, categoryId, onlyUncategorized == true, groupBy, format ?? "csv"),
                ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            var file = result.Value!;
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization($"perm:{Permissions.ReportsRead}");

        g.MapGet("/export/financial", async (
                HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to, string? groupBy,
                string? format, IDispatcher d, CancellationToken ct) =>
        {
            var result = await d.QueryAsync(
                new ExportFinancialReportQuery(branchId, from, to, groupBy, format ?? "xlsx"), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            var file = result.Value!;
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization($"perm:{Permissions.ReportsRead}");

        return g;
    }
}
