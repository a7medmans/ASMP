using ASMP.Api.Extensions;
using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Auth;
using ASMP.Application.Modules.Sales.Commands;
using ASMP.Application.Modules.Sales.Dtos;
using ASMP.Application.Modules.Sales.Queries;
using Microsoft.AspNetCore.Mvc;

namespace ASMP.Api.Endpoints;

internal static class PosEndpoints
{
    public static RouteGroupBuilder MapPosEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/pos").WithTags("POS").RequireAuthorization();

        g.MapGet("/payment-methods", async (HttpContext ctx, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var items = await dispatcher.QueryAsync(new ListPaymentMethodsQuery(), ct);
            return items.ToApiOk(ctx);
        }).RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapGet("/customers/{customerId:long}/credit", async (
                HttpContext ctx, long customerId, long? branchId, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetPosCustomerCreditQuery(customerId, branchId), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapGet("/suggestions", async (
                HttpContext ctx, long? branchId, int? limit, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var items = await dispatcher.QueryAsync(new GetPosSuggestionsQuery(branchId, limit ?? 8), ct);
            return items.ToApiOk(ctx);
        }).RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapGet("/holds", async (HttpContext ctx, long? branchId, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var items = await dispatcher.QueryAsync(new ListPosHoldsQuery(branchId), ct);
            return items.ToApiOk(ctx);
        }).RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapGet("/holds/{id:long}", async (HttpContext ctx, long id, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetPosHoldQuery(id), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapPost("/holds", async (
                HttpContext ctx, [FromBody] PosHoldRequest req, long? branchId,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(new SavePosHoldCommand(req, branchId, cu.UserId.Value), ct);
            return result.ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.SalesWrite}");

        g.MapDelete("/holds/{id:long}", async (HttpContext ctx, long id, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.SendAsync(new DeletePosHoldCommand(id), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.SalesWrite}");

        g.MapPost("/checkout", async (
                HttpContext ctx, [FromBody] PosCheckoutRequest req, long? branchId,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(new PosCheckoutCommand(req, branchId, cu.UserId.Value), ct);
            return result.IsSuccess
                ? result.ToApiCreated(ctx, $"/api/v1/pos/receipt/{result.Value!.InvoiceId}")
                : result.ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.SalesWrite}");

        g.MapGet("/receipt/{invoiceId:long}", async (HttpContext ctx, long invoiceId, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetPosReceiptQuery(invoiceId), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.SalesRead}");

        return g;
    }
}
