using ASMP.Api.Extensions;
using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Customers.Commands;
using ASMP.Application.Modules.Customers.Dtos;
using ASMP.Application.Modules.Customers.Queries;
using Microsoft.AspNetCore.Mvc;

namespace ASMP.Api.Endpoints;

internal static class CustomersEndpoints
{
    public static RouteGroupBuilder MapCustomerEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/customers")
            .WithTags("Customers")
            .RequireAuthorization();

        g.MapGet("", async (
                HttpContext ctx,
                int? page, int? pageSize, string? search, string? phone, string? sortBy, bool? sortDescending,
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
            var result = await dispatcher.QueryAsync(new ListCustomersQuery(req, phone), ct);
            return result.ToApiPaged(ctx);
        })
        .WithName("ListCustomers")
        .RequireAuthorization($"perm:{Permissions.CustomersRead}")
        .Produces<ApiPagedResponse<CustomerListItemDto>>();

        g.MapGet("/lookup", async (HttpContext ctx, string q, int? limit, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var items = await dispatcher.QueryAsync(new LookupCustomersQuery(q, limit ?? 10), ct);
            return items.ToApiOk(ctx);
        })
        .WithName("LookupCustomers")
        .RequireAuthorization($"perm:{Permissions.CustomersRead}");

        g.MapGet("/by-phone", async (HttpContext ctx, string phone, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetCustomerByPhoneQuery(phone), ct)).ToApiResult(ctx))
        .WithName("GetCustomerByPhone")
        .RequireAuthorization($"perm:{Permissions.CustomersRead}");

        g.MapGet("/stats", async (HttpContext ctx, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var stats = await dispatcher.QueryAsync(new GetCustomerStatsQuery(), ct);
            return stats.ToApiOk(ctx);
        })
        .WithName("GetCustomerStats")
        .RequireAuthorization($"perm:{Permissions.CustomersRead}");

        g.MapGet("/{id:long}/profile", async (HttpContext ctx, long id, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetCustomerProfileQuery(id), ct)).ToApiResult(ctx))
        .WithName("GetCustomerProfile")
        .RequireAuthorization($"perm:{Permissions.CustomersRead}");

        g.MapGet("/{id:long}/notes", async (
                HttpContext ctx, long id, int? page, int? pageSize,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20 };
            var result = await dispatcher.QueryAsync(new ListCustomerNotesQuery(id, req), ct);
            return result.ToApiPaged(ctx);
        })
        .WithName("ListCustomerNotes")
        .RequireAuthorization($"perm:{Permissions.CustomersRead}");

        g.MapGet("/{id:long}/work-timeline", async (
                HttpContext ctx, long id, int? page, int? pageSize, byte? category,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20 };
            CustomerWorkEventCategory? cat = category is >= 1 and <= 4
                ? (CustomerWorkEventCategory)category.Value
                : null;
            var result = await dispatcher.QueryAsync(new ListCustomerWorkTimelineQuery(id, req, cat), ct);
            return result.ToApiPaged(ctx);
        })
        .WithName("ListCustomerWorkTimeline")
        .RequireAuthorization($"perm:{Permissions.CustomersRead}");

        g.MapGet("/{id:long}/activity", async (
                HttpContext ctx, long id, int? page, int? pageSize,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20 };
            var result = await dispatcher.QueryAsync(new ListCustomerActivityQuery(id, req), ct);
            return result.ToApiPaged(ctx);
        })
        .WithName("ListCustomerActivity")
        .RequireAuthorization($"perm:{Permissions.CustomersRead}");

        g.MapGet("/{id:long}", async (HttpContext ctx, long id, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetCustomerByIdQuery(id), ct)).ToApiResult(ctx))
        .WithName("GetCustomerById")
        .RequireAuthorization($"perm:{Permissions.CustomersRead}");

        g.MapPost("", async (
                HttpContext ctx,
                [FromBody] CreateCustomerRequest req,
                ICurrentUser cu,
                IDispatcher dispatcher,
                CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new CreateCustomerCommand(req, cu.UserId), ct);
            return result.ToApiCreated(ctx, $"/api/v{ctx.GetRequestedApiVersion()?.MajorVersion ?? 1}/customers/{result.Value?.Id}");
        })
        .WithName("CreateCustomer")
        .RequireAuthorization($"perm:{Permissions.CustomersWrite}");

        g.MapPost("/{id:long}/notes", async (
                HttpContext ctx, long id,
                [FromBody] CreateCustomerNoteRequest req,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.SendAsync(new AddCustomerNoteCommand(id, req, cu.UserId), ct)).ToApiCreated(ctx, ""))
        .WithName("AddCustomerNote")
        .RequireAuthorization($"perm:{Permissions.CustomersWrite}");

        g.MapPut("/{id:long}/notes/{noteId:long}", async (
                HttpContext ctx, long id, long noteId,
                [FromBody] UpdateCustomerNoteRequest req,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.SendAsync(new UpdateCustomerNoteCommand(id, noteId, req, cu.UserId), ct)).ToApiResult(ctx))
        .WithName("UpdateCustomerNote")
        .RequireAuthorization($"perm:{Permissions.CustomersWrite}");

        g.MapDelete("/{id:long}/notes/{noteId:long}", async (
                HttpContext ctx, long id, long noteId,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.SendAsync(new DeleteCustomerNoteCommand(id, noteId, cu.UserId), ct)).ToApiResult(ctx))
        .WithName("DeleteCustomerNote")
        .RequireAuthorization($"perm:{Permissions.CustomersWrite}");

        g.MapPut("/{id:long}", async (
                HttpContext ctx,
                long id,
                [FromBody] UpdateCustomerRequest req,
                ICurrentUser cu,
                IDispatcher dispatcher,
                CancellationToken ct) =>
            (await dispatcher.SendAsync(new UpdateCustomerCommand(id, req, cu.UserId), ct)).ToApiResult(ctx))
        .WithName("UpdateCustomer")
        .RequireAuthorization($"perm:{Permissions.CustomersWrite}");

        g.MapDelete("/{id:long}", async (
                HttpContext ctx,
                long id,
                ICurrentUser cu,
                IDispatcher dispatcher,
                CancellationToken ct) =>
            (await dispatcher.SendAsync(new DeleteCustomerCommand(id, cu.UserId), ct)).ToApiResult(ctx))
        .WithName("DeleteCustomer")
        .RequireAuthorization($"perm:{Permissions.CustomersDelete}");

        return g;
    }
}
