using ASMP.Api.Extensions;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Domain.Auth;
using Microsoft.AspNetCore.Mvc;

namespace ASMP.Api.Endpoints;

internal static class UsersEndpoints
{
    public static RouteGroupBuilder MapUsersEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/users")
            .WithTags("Users")
            .RequireAuthorization($"perm:{Permissions.UsersRead}");

        g.MapGet("", async (
                HttpContext ctx,
                int? page, int? pageSize, string? search,
                IUserManagementService svc, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20, Search = search };
            var result = await svc.ListAsync(req, ct);
            return result.ToApiPaged(ctx);
        })
        .WithName("ListUsers");

        g.MapGet("/{id:long}", async (HttpContext ctx, long id, IUserManagementService svc, CancellationToken ct) =>
            (await svc.GetByIdAsync(id, ct)).ToApiResult(ctx))
        .WithName("GetUserById");

        g.MapPost("", async (
                HttpContext ctx,
                [FromBody] CreateUserRequest req,
                ICurrentUser cu,
                IUserManagementService svc,
                CancellationToken ct) =>
        {
            var result = await svc.CreateAsync(req, cu.UserId, ct);
            return result.ToApiCreated(ctx, $"/api/v{ctx.GetRequestedApiVersion()?.MajorVersion ?? 1}/users/{result.Value?.Id}");
        })
        .WithName("CreateUser")
        .RequireAuthorization($"perm:{Permissions.UsersWrite}");

        g.MapPut("/{id:long}", async (
                HttpContext ctx,
                long id,
                [FromBody] UpdateUserRequest req,
                ICurrentUser cu,
                IUserManagementService svc,
                CancellationToken ct) =>
            (await svc.UpdateAsync(id, req, cu.UserId, ct)).ToApiResult(ctx))
        .WithName("UpdateUser")
        .RequireAuthorization($"perm:{Permissions.UsersWrite}");

        g.MapPost("/{id:long}/deactivate", async (
                HttpContext ctx,
                long id,
                ICurrentUser cu,
                IUserManagementService svc,
                CancellationToken ct) =>
            (await svc.DeactivateAsync(id, cu.UserId, ct)).ToApiResult(ctx))
        .WithName("DeactivateUser")
        .RequireAuthorization($"perm:{Permissions.UsersManage}");

        g.MapPost("/{id:long}/reactivate", async (
                HttpContext ctx,
                long id,
                ICurrentUser cu,
                IUserManagementService svc,
                CancellationToken ct) =>
            (await svc.ReactivateAsync(id, cu.UserId, ct)).ToApiResult(ctx))
        .WithName("ReactivateUser")
        .RequireAuthorization($"perm:{Permissions.UsersManage}");

        g.MapPost("/{id:long}/reset-password", async (
                HttpContext ctx,
                long id,
                [FromBody] ResetUserPasswordRequest req,
                ICurrentUser cu,
                IUserManagementService svc,
                CancellationToken ct) =>
            (await svc.ResetPasswordAsync(id, req, cu.UserId, ct)).ToApiResult(ctx))
        .WithName("ResetUserPassword")
        .RequireAuthorization($"perm:{Permissions.UsersManage}");

        g.MapPut("/{id:long}/branches", async (
                HttpContext ctx,
                long id,
                [FromBody] AssignUserBranchesRequest req,
                IUserManagementService svc,
                CancellationToken ct) =>
            (await svc.AssignBranchesAsync(id, req, ct)).ToApiResult(ctx))
        .WithName("AssignUserBranches")
        .RequireAuthorization($"perm:{Permissions.UsersManage}");

        return g;
    }
}
