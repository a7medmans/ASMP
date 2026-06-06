using ASMP.Api.Extensions;
using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Purchases.Commands;
using ASMP.Application.Modules.Purchases.Dtos;
using ASMP.Application.Modules.Purchases.Queries;
using Microsoft.AspNetCore.Mvc;

namespace ASMP.Api.Endpoints;

internal static class PurchasesEndpoints
{
    public static RouteGroupBuilder MapPurchasesEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/purchases").WithTags("Purchases").RequireAuthorization();

        g.MapGet("/suppliers", async (
                HttpContext ctx, int? page, int? pageSize, string? search, long? branchId, bool? activeOnly,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20, Search = search };
            var result = await dispatcher.QueryAsync(new ListSuppliersQuery(req, branchId, activeOnly), ct);
            return result.ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapGet("/suppliers/lookup", async (HttpContext ctx, string q, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var items = await dispatcher.QueryAsync(new LookupSuppliersQuery(q), ct);
            return items.ToApiOk(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapGet("/suppliers/{id:long}", async (HttpContext ctx, long id, long? branchId, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetSupplierQuery(id, branchId), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapPost("/suppliers", async (HttpContext ctx, [FromBody] CreateSupplierRequest req, ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(new CreateSupplierCommand(req, cu.UserId.Value), ct);
            return result.ToApiCreated(ctx, $"/api/v1/purchases/suppliers/{result.Value?.Id}");
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapPut("/suppliers/{id:long}", async (HttpContext ctx, long id, [FromBody] UpdateSupplierRequest req, ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await dispatcher.SendAsync(new UpdateSupplierCommand(id, req, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapDelete("/suppliers/{id:long}", async (HttpContext ctx, long id, ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await dispatcher.SendAsync(new DeleteSupplierCommand(id, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapGet("/invoices", async (
                HttpContext ctx, int? page, int? pageSize, string? search, long? branchId, long? supplierId,
                DateOnly? dateFrom, DateOnly? dateTo, byte? status,
                bool? outstandingOnly, bool? overdueOnly, bool? dueTodayOnly, bool? dueSoonOnly, string? agingBucket,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20, Search = search };
            var result = await dispatcher.QueryAsync(
                new ListPurchaseInvoicesQuery(
                    req, branchId, supplierId, dateFrom, dateTo, status,
                    outstandingOnly == true, overdueOnly == true, dueTodayOnly == true, dueSoonOnly == true,
                    agingBucket), ct);
            return result.ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapGet("/invoices/export", async (
                HttpContext ctx, string? search, long? branchId, long? supplierId,
                DateOnly? dateFrom, DateOnly? dateTo, byte? status,
                bool? outstandingOnly, bool? overdueOnly, bool? dueTodayOnly, bool? dueSoonOnly, string? agingBucket,
                string? format,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = 1, PageSize = 5000, Search = search };
            var result = await dispatcher.QueryAsync(
                new ExportPurchaseInvoicesQuery(
                    req, branchId, supplierId, dateFrom, dateTo, status,
                    outstandingOnly == true, overdueOnly == true, dueTodayOnly == true, dueSoonOnly == true,
                    agingBucket, format ?? "xlsx"),
                ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            return Results.File(result.Value!.Content, result.Value.ContentType, result.Value.FileName);
        }).RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapGet("/supplier-invoice-ref/suggest", async (
                HttpContext ctx, long? branchId, long? excludeInvoiceId,
                IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new SuggestSupplierInvoiceNumberQuery(branchId, excludeInvoiceId), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapGet("/invoices/{id:long}", async (HttpContext ctx, long id, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetPurchaseInvoiceQuery(id), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapPost("/invoices/draft", async (
                HttpContext ctx, [FromBody] SavePurchaseInvoiceRequest req, long? branchId, long? invoiceId,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(
                new SavePurchaseInvoiceDraftCommand(req, branchId, cu.UserId.Value, invoiceId), ct);
            return result.ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapPost("/invoices/post", async (
                HttpContext ctx, [FromBody] PostPurchaseInvoiceRequest req, long? branchId,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(new PostPurchaseInvoiceCommand(req, branchId, cu.UserId.Value), ct);
            return result.IsSuccess
                ? result.ToApiCreated(ctx, $"/api/v1/purchases/invoices/{result.Value!.Id}")
                : result.ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapPost("/invoices/{id:long}/payments", async (
                HttpContext ctx, long id, [FromBody] RecordPurchasePaymentRequest req,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await dispatcher.SendAsync(new RecordPurchasePaymentCommand(id, req, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapPost("/payments/bulk", async (
                HttpContext ctx, [FromBody] RecordBulkPurchasePaymentRequest req,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await dispatcher.SendAsync(new RecordBulkPurchasePaymentCommand(req, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapGet("/intelligence/reorder-suggestions", async (
                HttpContext ctx, long? branchId, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetReorderSuggestionsQuery(branchId), ct)).ToApiOk(ctx))
            .RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapPost("/intelligence/price-variance", async (
                HttpContext ctx, [FromBody] CheckPurchasePriceVarianceRequest req, long? branchId,
                IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new CheckPurchasePriceVarianceQuery(branchId, req), ct)).ToApiOk(ctx))
            .RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapPost("/invoices/{id:long}/void", async (
                HttpContext ctx, long id, [FromBody] VoidPurchaseInvoiceRequest? req,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await dispatcher.SendAsync(new VoidPurchaseInvoiceCommand(id, req?.Reason, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapPost("/returns", async (
                HttpContext ctx, [FromBody] CreatePurchaseReturnRequest req,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(new CreatePurchaseReturnCommand(req, cu.UserId.Value), ct);
            return result.IsSuccess
                ? result.ToApiCreated(ctx, $"/api/v1/purchases/invoices/{req.InvoiceId}")
                : result.ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapGet("/reports/aging", async (
                HttpContext ctx, long? branchId, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetApAgingQuery(branchId), ct)).ToApiOk(ctx))
            .RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapGet("/orders", async (
                HttpContext ctx, int? page, int? pageSize, string? search, long? branchId, long? supplierId, byte? status,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20, Search = search };
            var result = await dispatcher.QueryAsync(new ListPurchaseOrdersQuery(req, branchId, status, supplierId), ct);
            return result.ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapGet("/orders/{id:long}", async (HttpContext ctx, long id, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetPurchaseOrderQuery(id), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapPost("/orders/draft", async (
                HttpContext ctx, [FromBody] SavePurchaseOrderRequest req, long? branchId, long? orderId,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await dispatcher.SendAsync(new SavePurchaseOrderCommand(req, branchId, cu.UserId.Value, orderId), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapPost("/orders/{id:long}/approve", async (HttpContext ctx, long id, ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await dispatcher.SendAsync(new ApprovePurchaseOrderCommand(id, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapPost("/orders/{id:long}/cancel", async (HttpContext ctx, long id, ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await dispatcher.SendAsync(new CancelPurchaseOrderCommand(id, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapGet("/receipts", async (
                HttpContext ctx, int? page, int? pageSize, string? search, long? branchId, long? orderId, byte? status,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20, Search = search };
            var result = await dispatcher.QueryAsync(new ListGoodsReceiptsQuery(req, branchId, orderId, status), ct);
            return result.ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapGet("/receipts/{id:long}", async (HttpContext ctx, long id, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetGoodsReceiptQuery(id), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapPost("/receipts", async (
                HttpContext ctx, [FromBody] CreateGoodsReceiptRequest req, ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(new CreateGoodsReceiptCommand(req, cu.UserId.Value), ct);
            return result.IsSuccess
                ? result.ToApiCreated(ctx, $"/api/v1/purchases/receipts/{result.Value!.Id}")
                : result.ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapPost("/receipts/{id:long}/post", async (HttpContext ctx, long id, ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await dispatcher.SendAsync(new PostGoodsReceiptCommand(id, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapPost("/receipts/{id:long}/invoice", async (HttpContext ctx, long id, ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(new CreateInvoiceFromGrnCommand(id, cu.UserId.Value), ct);
            return result.IsSuccess
                ? result.ToApiCreated(ctx, $"/api/v1/purchases/invoices/{result.Value!.Id}")
                : result.ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapGet("/match", async (
                HttpContext ctx, long? invoiceId, long? orderId, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetThreeWayMatchQuery(invoiceId, orderId), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapGet("/suppliers/{id:long}/credit", async (
                HttpContext ctx, long id, long? branchId, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetSupplierCreditQuery(id, branchId), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapPost("/suppliers/{id:long}/refunds", async (
                HttpContext ctx, long id, [FromBody] RecordSupplierRefundRequest req, long? branchId,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await dispatcher.SendAsync(
                new RecordSupplierRefundCommand(id, req, branchId, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapPost("/invoices/{id:long}/apply-credit", async (
                HttpContext ctx, long id, [FromBody] ApplySupplierCreditRequest req,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await dispatcher.SendAsync(
                new ApplySupplierCreditToInvoiceCommand(id, req, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesWrite}");

        g.MapGet("/suppliers/{id:long}/history", async (
                HttpContext ctx, long id, int? page, int? pageSize, long? branchId, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20 };
            var result = await dispatcher.QueryAsync(new ListSupplierPurchaseHistoryQuery(id, req, branchId), ct);
            return result.ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        g.MapGet("/reports", async (
                HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetPurchaseReportQuery(branchId, from, to), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.PurchasesRead}");

        return g;
    }
}
