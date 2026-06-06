using ASMP.Api.Extensions;
using ASMP.Application.Auth;
using Microsoft.AspNetCore.Mvc;

namespace ASMP.Api.Endpoints;

internal static class BranchesEndpoints
{
    public static RouteGroupBuilder MapBranchesEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/branches")
            .WithTags("Branches")
            .RequireAuthorization($"perm:{Permissions.BranchesRead}");

        g.MapGet("", async (HttpContext ctx, IBranchManagementService svc, CancellationToken ct) =>
        {
            var items = await svc.ListAsync(ct);
            return Results.Ok(new { success = true, data = items });
        })
        .WithName("ListBranches");

        g.MapGet("/{id:long}", async (HttpContext ctx, long id, IBranchManagementService svc, CancellationToken ct) =>
            (await svc.GetByIdAsync(id, ct)).ToApiResult(ctx))
        .WithName("GetBranchById");

        g.MapPost("", async (
                HttpContext ctx,
                [FromBody] CreateBranchRequest req,
                IBranchManagementService svc,
                CancellationToken ct) =>
        {
            var result = await svc.CreateAsync(req, ct);
            return result.ToApiCreated(ctx, $"/api/v{ctx.GetRequestedApiVersion()?.MajorVersion ?? 1}/branches/{result.Value?.Id}");
        })
        .WithName("CreateBranch")
        .RequireAuthorization($"perm:{Permissions.BranchesWrite}");

        g.MapPut("/{id:long}", async (
                HttpContext ctx,
                long id,
                [FromBody] UpdateBranchRequest req,
                IBranchManagementService svc,
                CancellationToken ct) =>
            (await svc.UpdateAsync(id, req, ct)).ToApiResult(ctx))
        .WithName("UpdateBranch")
        .RequireAuthorization($"perm:{Permissions.BranchesWrite}");

        g.MapPost("/{id:long}/deactivate", async (
                HttpContext ctx,
                long id,
                IBranchManagementService svc,
                CancellationToken ct) =>
            (await svc.DeactivateAsync(id, ct)).ToApiResult(ctx))
        .WithName("DeactivateBranch")
        .RequireAuthorization($"perm:{Permissions.BranchesWrite}");

        return g;
    }
}
