using ASMP.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace ASMP.Infrastructure.Auth;

public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}

internal sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
            return Task.CompletedTask;

        if (context.User.HasClaim("is_global_admin", "true"))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        if (context.User.HasClaim("permission", requirement.Permission))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

internal sealed class BranchContext(IHttpContextAccessor http) : IBranchContext
{
    public long? BranchId
    {
        get
        {
            var claim = http.HttpContext?.User.FindFirst("branch_id")?.Value;
            return long.TryParse(claim, out var id) ? id : null;
        }
    }

    public bool IsGlobalAdmin =>
        http.HttpContext?.User.HasClaim("is_global_admin", "true") == true;
}
