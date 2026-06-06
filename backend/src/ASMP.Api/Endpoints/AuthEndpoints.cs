using ASMP.Api.Extensions;
using ASMP.Application.Auth;
using ASMP.Domain.Auth;
using Microsoft.AspNetCore.Mvc;

namespace ASMP.Api.Endpoints;

internal static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/auth").WithTags("Auth");

        g.MapPost("/login", async (HttpContext ctx, [FromBody] LoginRequest req, IAuthService svc, CancellationToken ct) =>
        {
            var result = await svc.LoginAsync(req, ctx.GetClientIp(), ct);
            return result.ToApiResult(ctx);
        })
        .WithName("Login")
        .AllowAnonymous();

        g.MapPost("/login-branches-preview", async (
                HttpContext ctx,
                [FromBody] LoginBranchesPreviewRequest req,
                IAuthService svc,
                CancellationToken ct) =>
            (await svc.LoginBranchesPreviewAsync(req, ct)).ToApiResult(ctx))
        .WithName("LoginBranchesPreview")
        .AllowAnonymous();

        g.MapPost("/switch-branch", async (
                HttpContext ctx,
                ICurrentUser cu,
                [FromBody] SwitchBranchRequest req,
                IAuthService svc,
                CancellationToken ct) =>
        {
            if (cu.UserId is null) return Results.Unauthorized();
            var result = await svc.SwitchBranchAsync(cu.UserId.Value, req, ctx.GetClientIp(), ct);
            return result.ToApiResult(ctx);
        })
        .WithName("SwitchBranch")
        .RequireAuthorization();

        g.MapPost("/refresh", async (HttpContext ctx, [FromBody] RefreshTokenRequest req, IAuthService svc, CancellationToken ct) =>
        {
            var result = await svc.RefreshTokenAsync(req, ctx.GetClientIp(), ct);
            return result.ToApiResult(ctx);
        })
        .WithName("RefreshToken")
        .AllowAnonymous();

        g.MapPost("/logout", async (
                HttpContext ctx,
                ICurrentUser cu,
                [FromBody] LogoutRequest req,
                IAuthService svc,
                CancellationToken ct) =>
        {
            if (cu.UserId is null) return Results.Unauthorized();
            var result = await svc.LogoutAsync(cu.UserId.Value, req, ct);
            return result.ToApiResult(ctx);
        })
        .WithName("Logout")
        .RequireAuthorization();

        g.MapPost("/register", async (HttpContext ctx, [FromBody] RegisterRequest req, IAuthService svc, CancellationToken ct) =>
            (await svc.RegisterAsync(req, ct)).ToApiResult(ctx))
        .WithName("Register")
        .RequireAuthorization($"perm:{Permissions.UsersManage}");

        g.MapGet("/me", async (HttpContext ctx, ICurrentUser cu, IAuthService svc, CancellationToken ct) =>
        {
            if (cu.UserId is null) return Results.Unauthorized();
            var result = await svc.GetCurrentUserAsync(cu.UserId.Value, cu.BranchId, ct);
            return result.ToApiResult(ctx);
        })
        .WithName("GetCurrentUser")
        .RequireAuthorization();

        g.MapPost("/change-password", async (
                HttpContext ctx,
                ICurrentUser cu,
                [FromBody] ChangePasswordRequest req,
                IAuthService svc,
                CancellationToken ct) =>
        {
            if (cu.UserId is null) return Results.Unauthorized();
            var result = await svc.ChangePasswordAsync(cu.UserId.Value, req, ct);
            return result.ToApiResult(ctx);
        })
        .WithName("ChangePassword")
        .RequireAuthorization();

        return g;
    }
}
