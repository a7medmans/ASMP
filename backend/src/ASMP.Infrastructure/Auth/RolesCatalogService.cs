using ASMP.Application.Auth;
using ASMP.Domain.Auth;
using ASMP.Domain.Common;
using ASMP.Infrastructure.Identity;
using ASMP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Auth;

internal sealed class RolesCatalogService(AsmpDbContext db, IPermissionService permissions) : IRolesCatalogService
{
    public async Task<IReadOnlyList<RoleDto>> ListRolesAsync(CancellationToken ct)
    {
        var roles = await db.Roles.AsNoTracking()
            .Where(r => SystemRoles.All.Contains(r.Name!))
            .ToListAsync(ct);

        var counts = await db.RolePermissions.AsNoTracking()
            .Join(db.Roles.AsNoTracking(), rp => rp.RoleId, r => r.Id, (rp, r) => new { r.Name, rp.PermissionId })
            .Where(x => SystemRoles.All.Contains(x.Name!))
            .GroupBy(x => x.Name!)
            .Select(g => new { RoleName = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.RoleName, x => x.Count, ct);

        return SystemRoles.All
            .Select(name => roles.FirstOrDefault(r => r.Name == name))
            .Where(r => r is not null)
            .Select(r => new RoleDto(
                r!.Name!,
                r.NameAr ?? RoleNameAr(r.Name!),
                r.Description ?? RoleDescription(r.Name!),
                counts.GetValueOrDefault(r.Name!)))
            .ToList();
    }

    public async Task<PermissionMatrixDto> GetPermissionsMatrixAsync(CancellationToken ct)
    {
        var roles = await ListRolesAsync(ct);
        var permissionRows = await db.Permissions.AsNoTracking()
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Code)
            .ToListAsync(ct);

        var roleIds = await db.Roles.AsNoTracking()
            .Where(r => SystemRoles.All.Contains(r.Name!))
            .ToDictionaryAsync(r => r.Name!, r => r.Id, ct);

        var granted = await db.RolePermissions.AsNoTracking()
            .Where(rp => roleIds.Values.Contains(rp.RoleId))
            .Select(rp => new { rp.RoleId, rp.PermissionId })
            .ToListAsync(ct);

        var grantedSet = granted
            .GroupBy(x => x.RoleId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => x.PermissionId).ToHashSet());

        var rows = permissionRows.Select(p =>
        {
            var access = roles.ToDictionary(
                role => role.Name,
                role =>
                {
                    if (!roleIds.TryGetValue(role.Name, out var roleId))
                        return false;
                    return grantedSet.TryGetValue(roleId, out var set) && set.Contains(p.Id);
                },
                StringComparer.OrdinalIgnoreCase);

            return new PermissionMatrixRowDto(
                p.Code,
                PermissionLabels.LabelAr(p.Code),
                p.Module,
                PermissionLabels.ModuleLabelAr(p.Module),
                access);
        }).ToList();

        return new PermissionMatrixDto(roles, rows);
    }

    public async Task<Result> UpdateRolePermissionsAsync(
        string roleName,
        UpdateRolePermissionsRequest request,
        IReadOnlyList<string> actorRoles,
        CancellationToken ct)
    {
        var normalized = roleName.Trim();
        if (!SystemRoles.All.Contains(normalized))
            return Error.NotFound("Roles.NotFound", "الدور غير موجود");

        if (normalized == SystemRoles.Admin &&
            !actorRoles.Contains(SystemRoles.Admin, StringComparer.OrdinalIgnoreCase))
        {
            return Error.Forbidden(
                "Roles.AdminOnly",
                "تعديل صلاحيات مدير النظام متاح لمدير النظام فقط");
        }

        var codes = request.PermissionCodes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (codes.Count == 0)
            return Error.Validation("Roles.PermissionsRequired", "يجب اختيار صلاحية واحدة على الأقل");

        var invalid = codes
            .Where(c => !Permissions.All.Any(p => string.Equals(p, c, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        if (invalid.Count > 0)
        {
            return Error.Validation(
                "Roles.InvalidPermission",
                $"صلاحيات غير معروفة: {string.Join(", ", invalid)}");
        }

        var role = await db.Roles.FirstOrDefaultAsync(r => r.Name == normalized, ct);
        if (role is null)
            return Error.NotFound("Roles.NotFound", "الدور غير موجود");

        var permIds = await db.Permissions
            .Where(p => codes.Contains(p.Code))
            .Select(p => new { p.Id, p.Code })
            .ToListAsync(ct);

        if (permIds.Count != codes.Count)
            return Error.Validation("Roles.InvalidPermission", "بعض الصلاحيات غير موجودة في النظام");

        var permIdList = permIds.Select(p => p.Id).ToList();

        var existing = await db.RolePermissions.Where(rp => rp.RoleId == role.Id).ToListAsync(ct);
        db.RolePermissions.RemoveRange(existing);

        foreach (var permId in permIdList)
            db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = permId });

        await db.SaveChangesAsync(ct);
        permissions.InvalidateCache();

        return Result.Success();
    }

    private static string? RoleNameAr(string role) => role switch
    {
        SystemRoles.Admin => "مدير النظام",
        SystemRoles.Manager => "مدير",
        SystemRoles.Cashier => "أمين صندوق",
        SystemRoles.Technician => "فني",
        SystemRoles.Viewer => "مشاهد",
        _ => null,
    };

    private static string? RoleDescription(string role) => role switch
    {
        SystemRoles.Admin => "صلاحيات كاملة",
        SystemRoles.Manager => "إدارة الفرع والعمليات",
        SystemRoles.Cashier => "المبيعات والعملاء",
        SystemRoles.Technician => "مركز الخدمة",
        SystemRoles.Viewer => "قراءة فقط",
        _ => null,
    };
}
