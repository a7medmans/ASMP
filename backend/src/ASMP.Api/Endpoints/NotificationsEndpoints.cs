using ASMP.Api.Extensions;
using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Notifications.Commands;
using ASMP.Application.Modules.Notifications.Dtos;
using ASMP.Application.Modules.Notifications.Queries;
using Microsoft.AspNetCore.Mvc;

namespace ASMP.Api.Endpoints;

internal static class NotificationsEndpoints
{
    public static RouteGroupBuilder MapNotificationsEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/notifications").WithTags("Notifications").RequireAuthorization();

        g.MapGet("", async (HttpContext ctx, int? page, int? pageSize, bool? unreadOnly, IDispatcher d, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20 };
            return (await d.QueryAsync(new ListNotificationsQuery(req, unreadOnly), ct)).ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.NotificationsRead}");

        g.MapGet("/unread-count", async (HttpContext ctx, IDispatcher d, CancellationToken ct) =>
        {
            var count = await d.QueryAsync(new GetUnreadCountQuery(), ct);
            return Results.Ok(new { count });
        }).RequireAuthorization($"perm:{Permissions.NotificationsRead}");

        g.MapGet("/alerts", async (HttpContext ctx, long? branchId, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetNotificationAlertsQuery(branchId), ct)).ToApiOk(ctx))
            .RequireAuthorization($"perm:{Permissions.NotificationsRead}");

        g.MapGet("/{id:long}", async (HttpContext ctx, long id, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetNotificationQuery(id), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.NotificationsRead}");

        g.MapPost("/{id:long}/read", async (HttpContext ctx, long id, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new MarkNotificationReadCommand(id, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.NotificationsWrite}");

        g.MapPost("/read-all", async (HttpContext ctx, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var count = await d.SendAsync(new MarkAllNotificationsReadCommand(cu.UserId.Value), ct);
            return Results.Ok(new { marked = count });
        }).RequireAuthorization($"perm:{Permissions.NotificationsWrite}");

        g.MapGet("/templates", async (HttpContext ctx, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new ListNotificationTemplatesQuery(), ct)).ToApiOk(ctx))
            .RequireAuthorization($"perm:{Permissions.NotificationsManage}");

        g.MapPut("/templates/{id:int}", async (HttpContext ctx, int id, [FromBody] UpdateNotificationTemplateRequest req, IDispatcher d, CancellationToken ct) =>
            (await d.SendAsync(new UpdateNotificationTemplateCommand(id, req), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.NotificationsManage}");

        g.MapGet("/jobs", async (HttpContext ctx, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new ListScheduledJobsQuery(), ct)).ToApiOk(ctx))
            .RequireAuthorization($"perm:{Permissions.NotificationsManage}");

        g.MapPut("/jobs/{id:int}", async (HttpContext ctx, int id, [FromBody] UpdateScheduledJobRequest req, IDispatcher d, CancellationToken ct) =>
            (await d.SendAsync(new UpdateScheduledJobCommand(id, req), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.NotificationsManage}");

        g.MapPost("/jobs/run", async (HttpContext ctx, string? jobCode, IDispatcher d, CancellationToken ct) =>
            (await d.SendAsync(new RunScheduledJobsCommand(jobCode), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.NotificationsManage}");

        g.MapPost("/test", async (HttpContext ctx, [FromBody] SendTestNotificationRequest req, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
            (await d.SendAsync(new SendTestNotificationCommand(req, cu.UserId), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.NotificationsManage}");

        g.MapPost("/events", async (HttpContext ctx, [FromBody] PublishEventRequest req, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
            (await d.SendAsync(new PublishNotificationEventCommand(req, cu.UserId), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.NotificationsManage}");

        return g;
    }
}
