using ASMP.Api.Extensions;
using ASMP.Application.Auth;
using ASMP.Domain.Auth;

namespace ASMP.Api.Endpoints;

internal static class RolesEndpoints
{
    public static RouteGroupBuilder MapRolesEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/roles")
            .WithTags("Roles")
            .RequireAuthorization($"perm:{Permissions.UsersRead}");

        g.MapGet("", async (IRolesCatalogService svc, CancellationToken ct) =>
        {
            var roles = await svc.ListRolesAsync(ct);
            return Results.Ok(new { success = true, data = roles });
        })
        .WithName("ListRoles");

        g.MapGet("/permissions-matrix", async (IRolesCatalogService svc, CancellationToken ct) =>
        {
            var matrix = await svc.GetPermissionsMatrixAsync(ct);
            return Results.Ok(new { success = true, data = matrix });
        })
        .WithName("GetPermissionsMatrix");

        g.MapPut("/{roleName}/permissions", async (
            HttpContext ctx,
            string roleName,
            UpdateRolePermissionsRequest request,
            IRolesCatalogService svc,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            var result = await svc.UpdateRolePermissionsAsync(
                roleName, request, user.Roles.ToList(), ct);
            return result.ToApiResult(ctx);
        })
        .RequireAuthorization($"perm:{Permissions.UsersManage}")
        .WithName("UpdateRolePermissions");

        return g;
    }
}
