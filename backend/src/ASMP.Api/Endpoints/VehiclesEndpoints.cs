using ASMP.Api.Extensions;
using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Vehicles.Commands;
using ASMP.Application.Modules.Vehicles.Dtos;
using ASMP.Application.Modules.Vehicles.Queries;
using Microsoft.AspNetCore.Mvc;

namespace ASMP.Api.Endpoints;

internal static class VehiclesEndpoints
{
    public static RouteGroupBuilder MapVehicleEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/vehicles")
            .WithTags("Vehicles")
            .RequireAuthorization();

        g.MapGet("", async (
                HttpContext ctx,
                int? page, int? pageSize, string? search, string? plate, long? customerId,
                string? sortBy, bool? sortDescending,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest
            {
                Page = page ?? 1,
                PageSize = pageSize ?? 20,
                Search = search,
                SortBy = sortBy,
                SortDescending = sortDescending ?? false,
            };
            var result = await dispatcher.QueryAsync(new ListVehiclesQuery(req, plate, customerId), ct);
            return result.ToApiPaged(ctx);
        })
        .WithName("ListVehicles")
        .RequireAuthorization($"perm:{Permissions.VehiclesRead}");

        g.MapGet("/lookup", async (HttpContext ctx, string q, int? limit, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var items = await dispatcher.QueryAsync(new LookupVehiclesQuery(q, limit ?? 10), ct);
            return items.ToApiOk(ctx);
        })
        .WithName("LookupVehicles")
        .RequireAuthorization($"perm:{Permissions.VehiclesRead}");

        g.MapGet("/by-plate", async (HttpContext ctx, string plate, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetVehicleByPlateQuery(plate), ct)).ToApiResult(ctx))
        .WithName("GetVehicleByPlate")
        .RequireAuthorization($"perm:{Permissions.VehiclesRead}");

        g.MapGet("/stats", async (HttpContext ctx, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var stats = await dispatcher.QueryAsync(new GetVehicleStatsQuery(), ct);
            return stats.ToApiOk(ctx);
        })
        .WithName("GetVehicleStats")
        .RequireAuthorization($"perm:{Permissions.VehiclesRead}");

        g.MapGet("/makes", async (HttpContext ctx, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var makes = await dispatcher.QueryAsync(new ListMakesQuery(), ct);
            return makes.ToApiOk(ctx);
        })
        .WithName("ListVehicleMakes")
        .RequireAuthorization($"perm:{Permissions.VehiclesRead}");

        g.MapGet("/makes/{makeId:long}/models", async (HttpContext ctx, long makeId, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var models = await dispatcher.QueryAsync(new ListModelsQuery(makeId), ct);
            return models.ToApiOk(ctx);
        })
        .WithName("ListVehicleModels")
        .RequireAuthorization($"perm:{Permissions.VehiclesRead}");

        g.MapGet("/{id:long}/profile", async (HttpContext ctx, long id, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetVehicleProfileQuery(id), ct)).ToApiResult(ctx))
        .WithName("GetVehicleProfile")
        .RequireAuthorization($"perm:{Permissions.VehiclesRead}");

        g.MapGet("/{id:long}/mileage", async (
                HttpContext ctx, long id, int? page, int? pageSize,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20 };
            var result = await dispatcher.QueryAsync(new ListVehicleMileageQuery(id, req), ct);
            return result.ToApiPaged(ctx);
        })
        .WithName("ListVehicleMileage")
        .RequireAuthorization($"perm:{Permissions.VehiclesRead}");

        g.MapGet("/{id:long}/work-timeline", async (
                HttpContext ctx, long id, int? page, int? pageSize, byte? filter,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20 };
            var result = await dispatcher.QueryAsync(new ListVehicleWorkTimelineQuery(id, req, filter), ct);
            return result.ToApiPaged(ctx);
        })
        .WithName("ListVehicleWorkTimeline")
        .RequireAuthorization($"perm:{Permissions.VehiclesRead}");

        g.MapGet("/{id:long}/activity", async (
                HttpContext ctx, long id, int? page, int? pageSize,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20 };
            var result = await dispatcher.QueryAsync(new ListVehicleActivityQuery(id, req), ct);
            return result.ToApiPaged(ctx);
        })
        .WithName("ListVehicleActivity")
        .RequireAuthorization($"perm:{Permissions.VehiclesRead}");

        g.MapGet("/{id:long}", async (HttpContext ctx, long id, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetVehicleByIdQuery(id), ct)).ToApiResult(ctx))
        .WithName("GetVehicleById")
        .RequireAuthorization($"perm:{Permissions.VehiclesRead}");

        g.MapPost("", async (
                HttpContext ctx,
                [FromBody] CreateVehicleRequest req,
                ICurrentUser cu,
                IDispatcher dispatcher,
                CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new CreateVehicleCommand(req, cu.UserId), ct);
            return result.ToApiCreated(ctx, $"/api/v{ctx.GetRequestedApiVersion()?.MajorVersion ?? 1}/vehicles/{result.Value?.Id}");
        })
        .WithName("CreateVehicle")
        .RequireAuthorization($"perm:{Permissions.VehiclesWrite}");

        g.MapPost("/{id:long}/mileage", async (
                HttpContext ctx, long id,
                [FromBody] RecordMileageRequest req,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.SendAsync(new RecordVehicleMileageCommand(id, req, cu.UserId), ct)).ToApiResult(ctx))
        .WithName("RecordVehicleMileage")
        .RequireAuthorization($"perm:{Permissions.VehiclesWrite}");

        g.MapPost("/{id:long}/oil-change", async (
                HttpContext ctx, long id,
                [FromBody] RecordOilChangeRequest req,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.SendAsync(new RecordOilChangeCommand(id, req, cu.UserId), ct)).ToApiResult(ctx))
        .WithName("RecordOilChange")
        .RequireAuthorization($"perm:{Permissions.VehiclesWrite}");

        g.MapPut("/{id:long}", async (
                HttpContext ctx, long id,
                [FromBody] UpdateVehicleRequest req,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.SendAsync(new UpdateVehicleCommand(id, req, cu.UserId), ct)).ToApiResult(ctx))
        .WithName("UpdateVehicle")
        .RequireAuthorization($"perm:{Permissions.VehiclesWrite}");

        g.MapDelete("/{id:long}", async (
                HttpContext ctx, long id,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.SendAsync(new DeleteVehicleCommand(id, cu.UserId), ct)).ToApiResult(ctx))
        .WithName("DeleteVehicle")
        .RequireAuthorization($"perm:{Permissions.VehiclesDelete}");

        return g;
    }
}
