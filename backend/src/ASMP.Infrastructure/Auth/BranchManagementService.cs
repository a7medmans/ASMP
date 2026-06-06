using ASMP.Application.Auth;
using ASMP.Domain.Common;
using ASMP.Infrastructure.Identity;
using ASMP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Auth;

internal sealed class BranchManagementService(AsmpDbContext db) : IBranchManagementService
{
    public async Task<IReadOnlyList<BranchListItemDto>> ListAsync(CancellationToken ct)
    {
        var branches = await db.Branches.AsNoTracking()
            .OrderByDescending(b => b.IsHeadOffice)
            .ThenBy(b => b.Code)
            .ToListAsync(ct);

        var userCounts = await db.UserBranches.AsNoTracking()
            .Join(db.Users.AsNoTracking(), ub => ub.UserId, u => u.Id, (ub, u) => new { ub.BranchId, u.IsActive })
            .Where(x => x.IsActive)
            .GroupBy(x => x.BranchId)
            .Select(g => new { BranchId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.BranchId, x => x.Count, ct);

        return branches.Select(b => new BranchListItemDto(
            b.Id,
            b.PublicId,
            b.Code,
            b.Name,
            b.NameAr,
            b.IsHeadOffice,
            b.IsActive,
            userCounts.GetValueOrDefault(b.Id))).ToList();
    }

    public async Task<Result<BranchDetailDto>> GetByIdAsync(long id, CancellationToken ct)
    {
        var branch = await db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, ct);
        if (branch is null)
            return Error.NotFound("Branches.NotFound", "الفرع غير موجود");

        return MapDetail(branch);
    }

    public async Task<Result<BranchDetailDto>> CreateAsync(CreateBranchRequest request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code))
            return Error.Validation("Branches.InvalidCode", "رمز الفرع مطلوب");

        if (await db.Branches.AnyAsync(b => b.Code == code, ct))
            return Error.Validation("Branches.DuplicateCode", "رمز الفرع مستخدم مسبقاً");

        if (request.IsHeadOffice && await db.Branches.AnyAsync(b => b.IsHeadOffice && b.IsActive, ct))
            return Error.Validation("Branches.HeadOfficeExists", "يوجد مقر رئيسي نشط بالفعل");

        var branch = new Branch
        {
            Code = code,
            Name = request.Name.Trim(),
            NameAr = request.NameAr?.Trim(),
            IsHeadOffice = request.IsHeadOffice,
            IsActive = true,
        };

        db.Branches.Add(branch);
        await db.SaveChangesAsync(ct);
        return MapDetail(branch);
    }

    public async Task<Result<BranchDetailDto>> UpdateAsync(long id, UpdateBranchRequest request, CancellationToken ct)
    {
        var branch = await db.Branches.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (branch is null)
            return Error.NotFound("Branches.NotFound", "الفرع غير موجود");

        if (request.IsHeadOffice && !branch.IsHeadOffice)
        {
            var otherHo = await db.Branches.AnyAsync(b => b.Id != id && b.IsHeadOffice && b.IsActive, ct);
            if (otherHo)
                return Error.Validation("Branches.HeadOfficeExists", "يوجد مقر رئيسي نشط بالفعل");
        }

        if (!request.IsActive && branch.IsHeadOffice)
            return Error.Validation("Branches.CannotDeactivateHo", "لا يمكن تعطيل المقر الرئيسي");

        branch.Name = request.Name.Trim();
        branch.NameAr = request.NameAr?.Trim();
        branch.IsHeadOffice = request.IsHeadOffice;
        branch.IsActive = request.IsActive;

        await db.SaveChangesAsync(ct);
        return MapDetail(branch);
    }

    public async Task<Result> DeactivateAsync(long id, CancellationToken ct)
    {
        var branch = await db.Branches.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (branch is null)
            return Error.NotFound("Branches.NotFound", "الفرع غير موجود");

        if (branch.IsHeadOffice)
            return Error.Validation("Branches.CannotDeactivateHo", "لا يمكن تعطيل المقر الرئيسي");

        var activeUsers = await db.UserBranches.AsNoTracking()
            .Join(db.Users.AsNoTracking(), ub => ub.UserId, u => u.Id, (ub, u) => new { ub.BranchId, u.IsActive })
            .CountAsync(x => x.BranchId == id && x.IsActive, ct);
        if (activeUsers > 0)
            return Error.Validation("Branches.HasActiveUsers", $"لا يمكن تعطيل الفرع — {activeUsers} مستخدم نشط مرتبط به");

        branch.IsActive = false;
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private static BranchDetailDto MapDetail(Branch branch) =>
        new(branch.Id, branch.PublicId, branch.Code, branch.Name, branch.NameAr,
            branch.IsHeadOffice, branch.IsActive, branch.CreatedAt);
}
