using ASMP.Application.Auth;
using ASMP.Domain.Auth;
using ASMP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace ASMP.Infrastructure.Auth;

internal sealed class PermissionService(AsmpDbContext db, IMemoryCache cache) : IPermissionService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);
    private static int _cacheVersion;

    public void InvalidateCache() => Interlocked.Increment(ref _cacheVersion);

    public async Task<IReadOnlyList<string>> GetPermissionsForRolesAsync(
        IEnumerable<string> roles, CancellationToken ct)
    {
        var roleList = roles.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (roleList.Count == 0) return [];

        var version = Volatile.Read(ref _cacheVersion);
        var cacheKey = $"perms:v{version}:roles:{string.Join(',', roleList.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))}";
        if (cache.TryGetValue(cacheKey, out IReadOnlyList<string>? cached) && cached is not null)
            return cached;

        var roleRows = await db.Roles.AsNoTracking()
            .Where(r => roleList.Contains(r.Name!))
            .Select(r => new { r.Id, r.Name })
            .ToListAsync(ct);

        var allPerms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var role in roleRows)
        {
            var codes = await db.RolePermissions.AsNoTracking()
                .Where(rp => rp.RoleId == role.Id)
                .Join(db.Permissions.AsNoTracking(), rp => rp.PermissionId, p => p.Id, (_, p) => p.Code)
                .ToListAsync(ct);

            if (codes.Count == 0 &&
                Permissions.RolePermissions.TryGetValue(role.Name!, out var fallback))
            {
                foreach (var code in fallback)
                    allPerms.Add(code);
            }
            else
            {
                foreach (var code in codes)
                    allPerms.Add(code);
            }
        }

        var result = allPerms.ToList();
        cache.Set(cacheKey, result, CacheDuration);
        return result;
    }

    public async Task<IReadOnlyList<string>> GetPermissionsForUserAsync(long userId, CancellationToken ct)
    {
        var version = Volatile.Read(ref _cacheVersion);
        var cacheKey = $"perms:v{version}:user:{userId}";
        if (cache.TryGetValue(cacheKey, out IReadOnlyList<string>? cached) && cached is not null)
            return cached;

        var roles = await db.UserRoles.AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .Join(db.Roles.AsNoTracking(), ur => ur.RoleId, r => r.Id, (_, r) => r.Name!)
            .ToListAsync(ct);

        var perms = await GetPermissionsForRolesAsync(roles, ct);
        cache.Set(cacheKey, perms, CacheDuration);
        return perms;
    }
}
