using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Domain.Common;
using ASMP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Auth;

internal sealed class BranchScopeService(AsmpDbContext db, ICurrentUser user) : IBranchScopeService
{
    public async Task<Result<IReadOnlyList<long>>> ResolveBranchIdsAsync(long? requestedBranchId, CancellationToken ct)
    {
        if (requestedBranchId.HasValue)
            return await ResolveSingleBranchAsync(requestedBranchId.Value, ct);

        if (user.IsGlobalAdmin)
        {
            var ids = await db.Branches.AsNoTracking()
                .Where(b => b.IsActive)
                .Select(b => b.Id)
                .ToListAsync(ct);
            return ids;
        }

        if (user.BranchId.HasValue)
            return new List<long> { user.BranchId.Value };

        return Array.Empty<long>();
    }

    private async Task<Result<IReadOnlyList<long>>> ResolveSingleBranchAsync(long branchId, CancellationToken ct)
    {
        if (user.IsGlobalAdmin)
        {
            var exists = await db.Branches.AsNoTracking()
                .AnyAsync(b => b.Id == branchId && b.IsActive, ct);
            if (!exists)
                return Error.NotFound("Branch.NotFound", "الفرع غير موجود أو غير نشط");
            return new List<long> { branchId };
        }

        if (!user.BranchId.HasValue)
            return Error.Validation("Branch.Required", "يجب تحديد الفرع أو تسجيل الدخول بفرع");

        if (branchId != user.BranchId.Value)
            return Error.Forbidden("Branch.Forbidden", "لا يمكن الوصول إلى بيانات فرع آخر. بدّل الفرع أولاً.");

        if (!user.UserId.HasValue)
            return Error.Unauthorized("Auth.Unauthenticated", "يجب تسجيل الدخول");

        var hasAccess = await db.UserBranches.AsNoTracking()
            .AnyAsync(ub =>
                ub.UserId == user.UserId.Value &&
                ub.BranchId == branchId &&
                ub.Branch.IsActive, ct);

        if (!hasAccess)
            return Error.Forbidden("Branch.Forbidden", "ليس لديك صلاحية على هذا الفرع");

        return new List<long> { branchId };
    }
}
