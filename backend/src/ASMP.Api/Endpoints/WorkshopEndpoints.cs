using ASMP.Api.Extensions;
using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Workshop.Commands;
using ASMP.Application.Modules.Workshop.Dtos;
using ASMP.Application.Modules.Workshop.Queries;
using Microsoft.AspNetCore.Mvc;

namespace ASMP.Api.Endpoints;

internal static class WorkshopEndpoints
{
    public static RouteGroupBuilder MapWorkshopEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/workshop").WithTags("Workshop").RequireAuthorization();

        g.MapGet("/dashboard", async (HttpContext ctx, long? branchId, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetWorkshopDashboardQuery(branchId), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.WorkshopRead}");

        g.MapGet("/visits", async (
                HttpContext ctx, int? page, int? pageSize, string? search, long? branchId, byte? status, bool? activeOnly,
                IDispatcher d, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20, Search = search };
            return (await d.QueryAsync(new ListVisitsQuery(req, branchId, status, activeOnly), ct)).ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.WorkshopRead}");

        g.MapGet("/visits/{id:long}", async (HttpContext ctx, long id, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetVisitQuery(id), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.WorkshopRead}");

        g.MapPost("/visits/check-in", async (HttpContext ctx, [FromBody] CheckInVisitRequest req, long? branchId, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new CheckInVisitCommand(req, cu.UserId.Value, branchId ?? cu.BranchId), ct)).ToApiCreated(ctx, "");
        }).RequireAuthorization($"perm:{Permissions.WorkshopWrite}");

        g.MapPost("/visits/{id:long}/check-out", async (HttpContext ctx, long id, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new CheckOutVisitCommand(id, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.WorkshopWrite}");

        g.MapGet("/service-orders", async (
                HttpContext ctx, int? page, int? pageSize, string? search, long? branchId, long? visitId, byte? status, long? technicianId,
                IDispatcher d, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20, Search = search };
            return (await d.QueryAsync(new ListServiceOrdersQuery(req, branchId, visitId, status, technicianId), ct)).ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.WorkshopRead}");

        g.MapGet("/service-orders/{id:long}", async (HttpContext ctx, long id, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetServiceOrderQuery(id), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.WorkshopRead}");

        g.MapPost("/service-orders", async (HttpContext ctx, [FromBody] CreateServiceOrderRequest req, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new CreateServiceOrderCommand(req, cu.UserId.Value), ct)).ToApiCreated(ctx, "");
        }).RequireAuthorization($"perm:{Permissions.WorkshopWrite}");

        g.MapPut("/service-orders/{id:long}", async (HttpContext ctx, long id, [FromBody] UpdateServiceOrderRequest req, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new UpdateServiceOrderCommand(id, req, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.WorkshopWrite}");

        g.MapPost("/service-orders/{id:long}/status", async (HttpContext ctx, long id, [FromBody] UpdateServiceOrderStatusRequest req, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new UpdateServiceOrderStatusCommand(id, req, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.WorkshopWrite}");

        g.MapPost("/service-orders/{id:long}/lines", async (HttpContext ctx, long id, [FromBody] AddServiceOrderLineRequest req, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new AddServiceOrderLineCommand(id, req, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.WorkshopWrite}");

        g.MapDelete("/service-orders/{id:long}/lines/{lineId:long}", async (HttpContext ctx, long id, long lineId, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new RemoveServiceOrderLineCommand(id, lineId, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.WorkshopWrite}");

        g.MapPost("/service-orders/{id:long}/consume-parts", async (HttpContext ctx, long id, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new ConsumeServiceOrderPartsCommand(id, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.WorkshopWrite}");

        g.MapPost("/service-orders/{id:long}/labor/start", async (HttpContext ctx, long id, [FromBody] StartLaborRequest req, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new StartLaborCommand(id, req, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.WorkshopWrite}");

        g.MapPost("/service-orders/{id:long}/labor/stop", async (HttpContext ctx, long id, [FromBody] StopLaborRequest req, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new StopLaborCommand(id, req, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.WorkshopWrite}");

        g.MapPost("/service-orders/{id:long}/invoice", async (HttpContext ctx, long id, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await d.SendAsync(new CreateInvoiceFromServiceOrderCommand(id, cu.UserId.Value), ct);
            return result.IsSuccess ? Results.Ok(new { invoiceId = result.Value }) : Results.BadRequest(result.Error);
        }).RequireAuthorization($"perm:{Permissions.WorkshopWrite}");

        g.MapGet("/vehicles/{vehicleId:long}/history", async (HttpContext ctx, long vehicleId, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetVehicleServiceHistoryQuery(vehicleId), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.WorkshopRead}");

        g.MapGet("/bays", async (HttpContext ctx, long? branchId, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new ListWorkshopBaysQuery(branchId), ct)).ToApiOk(ctx))
            .RequireAuthorization($"perm:{Permissions.WorkshopRead}");

        g.MapGet("/services", async (HttpContext ctx, bool? activeOnly, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new ListWorkshopServicesQuery(activeOnly), ct)).ToApiOk(ctx))
            .RequireAuthorization($"perm:{Permissions.WorkshopRead}");

        g.MapPost("/services", async (HttpContext ctx, [FromBody] UpsertWorkshopServiceRequest req, IDispatcher d, CancellationToken ct) =>
            (await d.SendAsync(new UpsertWorkshopServiceCommand(null, req), ct)).ToApiCreated(ctx, ""))
            .RequireAuthorization($"perm:{Permissions.WorkshopWrite}");

        g.MapPut("/services/{id:int}", async (HttpContext ctx, int id, [FromBody] UpsertWorkshopServiceRequest req, IDispatcher d, CancellationToken ct) =>
            (await d.SendAsync(new UpsertWorkshopServiceCommand(id, req), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.WorkshopWrite}");

        g.MapGet("/inspection-template", async (HttpContext ctx, int? templateId, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetInspectionTemplateQuery(templateId), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.WorkshopRead}");

        g.MapGet("/visits/{visitId:long}/inspection", async (HttpContext ctx, long visitId, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetVisitInspectionQuery(visitId), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.WorkshopRead}");

        g.MapPost("/visits/{visitId:long}/inspection", async (HttpContext ctx, long visitId, [FromBody] SaveInspectionRequest req, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new SaveInspectionCommand(visitId, req, cu.UserId.Value), ct)).ToApiCreated(ctx, "");
        }).RequireAuthorization($"perm:{Permissions.WorkshopWrite}");

        g.MapGet("/technicians", async (HttpContext ctx, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new ListTechniciansQuery(), ct)).ToApiOk(ctx))
            .RequireAuthorization($"perm:{Permissions.WorkshopRead}");

        return g;
    }
}
