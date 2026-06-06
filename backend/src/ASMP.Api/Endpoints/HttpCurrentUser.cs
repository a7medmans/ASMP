using System.Security.Claims;
using ASMP.Application.Auth;

namespace ASMP.Api.Endpoints;

internal sealed class HttpCurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    private ClaimsPrincipal? User => http.HttpContext?.User;

    public long? UserId =>
        long.TryParse(User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    public string? Username => User?.FindFirst(ClaimTypes.Name)?.Value;

    public IReadOnlyList<string> Roles =>
        User?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList() ?? [];

    public IReadOnlyList<string> Permissions =>
        User?.FindAll("permission").Select(c => c.Value).ToList() ?? [];

    public long? BranchId =>
        long.TryParse(User?.FindFirst("branch_id")?.Value, out var id) ? id : null;

    public bool IsGlobalAdmin =>
        User?.HasClaim("is_global_admin", "true") == true;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    public bool HasPermission(string permission) =>
        IsGlobalAdmin || Permissions.Contains(permission);
}

internal static class HttpContextExtensions
{
    public static string? GetClientIp(this HttpContext ctx) =>
        ctx.Connection.RemoteIpAddress?.ToString();
}
