using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Domain.Auth;
using ASMP.Domain.Common;
using ASMP.Infrastructure.Identity;
using ASMP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Auth;

internal sealed class UserManagementService(
    UserManager<ApplicationUser> userManager,
    AsmpDbContext db,
    IPermissionService permissions,
    IRefreshTokenService refreshTokens) : IUserManagementService
{
    public async Task<PagedResult<UserListItemDto>> ListAsync(PagedRequest request, CancellationToken ct)
    {
        var q = userManager.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var s = request.Search.Trim().ToLowerInvariant();
            q = q.Where(u =>
                u.UserName!.Contains(s) ||
                u.Email!.Contains(s) ||
                u.FullName.ToLower().Contains(s));
        }

        var total = await q.CountAsync(ct);
        var users = await q
            .OrderBy(u => u.FullName)
            .Skip(request.Skip)
            .Take(request.SafePageSize)
            .ToListAsync(ct);

        var items = new List<UserListItemDto>();
        foreach (var u in users)
        {
            var roles = await userManager.GetRolesAsync(u);
            items.Add(new UserListItemDto(
                u.Id, u.PublicId, u.UserName!, u.Email!, u.FullName,
                roles.ToList(), u.IsActive, u.IsGlobalAdmin, u.DefaultBranchId,
                null, u.CreatedAt));
        }

        return new PagedResult<UserListItemDto>(items, request.SafePage, request.SafePageSize, total);
    }

    public async Task<Result<UserDetailDto>> GetByIdAsync(long id, CancellationToken ct)
    {
        var user = await userManager.Users
            .Include(u => u.UserBranches).ThenInclude(ub => ub.Branch)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id, ct);

        if (user is null)
            return Error.NotFound("Users.NotFound", "المستخدم غير موجود");

        return await MapDetailAsync(user, ct);
    }

    public async Task<Result<UserDetailDto>> CreateAsync(CreateUserRequest request, long? createdBy, CancellationToken ct)
    {
        var guard = await ValidateActorCanAssignAsync(createdBy, request.Role, request.IsGlobalAdmin, null, ct);
        if (guard.IsFailure) return guard.Error;

        var user = new ApplicationUser
        {
            UserName = request.Username.Trim().ToLowerInvariant(),
            Email = request.Email.Trim().ToLowerInvariant(),
            FullName = request.FullName.Trim(),
            FullNameAr = request.FullNameAr?.Trim(),
            PhoneNumber = request.Phone?.Trim(),
            DefaultBranchId = request.DefaultBranchId,
            IsGlobalAdmin = request.IsGlobalAdmin,
            IsActive = true,
            EmailConfirmed = true,
            CreatedBy = createdBy,
        };

        var create = await userManager.CreateAsync(user, request.Password);
        if (!create.Succeeded)
        {
            var msg = string.Join("; ", create.Errors.Select(e => e.Description));
            return Error.Validation("Users.CreateFailed", msg);
        }

        await userManager.AddToRoleAsync(user, UserRoleMapper.ToRoleName(request.Role));

        if (request.BranchIds?.Count > 0)
            await AssignBranchesAsync(user.Id, new AssignUserBranchesRequest(request.BranchIds, request.DefaultBranchId), ct);

        user = await userManager.Users
            .Include(u => u.UserBranches).ThenInclude(ub => ub.Branch)
            .FirstAsync(u => u.Id == user.Id, ct);

        return await MapDetailAsync(user, ct);
    }

    public async Task<Result<UserDetailDto>> UpdateAsync(long id, UpdateUserRequest request, long? updatedBy, CancellationToken ct)
    {
        var user = await userManager.Users
            .Include(u => u.UserBranches).ThenInclude(ub => ub.Branch)
            .FirstOrDefaultAsync(u => u.Id == id, ct);

        if (user is null)
            return Error.NotFound("Users.NotFound", "المستخدم غير موجود");

        var guard = await ValidateActorCanAssignAsync(updatedBy, request.Role, request.IsGlobalAdmin, user, ct);
        if (guard.IsFailure) return guard.Error;

        user.Email = request.Email.Trim().ToLowerInvariant();
        user.FullName = request.FullName.Trim();
        user.FullNameAr = request.FullNameAr?.Trim();
        user.PhoneNumber = request.Phone?.Trim();
        user.DefaultBranchId = request.DefaultBranchId;
        user.IsActive = request.IsActive;
        user.IsGlobalAdmin = request.IsGlobalAdmin;
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = updatedBy;

        var update = await userManager.UpdateAsync(user);
        if (!update.Succeeded)
        {
            var msg = string.Join("; ", update.Errors.Select(e => e.Description));
            return Error.Validation("Users.UpdateFailed", msg);
        }

        var roleName = UserRoleMapper.ToRoleName(request.Role);
        var currentRoles = await userManager.GetRolesAsync(user);
        if (!currentRoles.Contains(roleName))
        {
            await userManager.RemoveFromRolesAsync(user, currentRoles);
            await userManager.AddToRoleAsync(user, roleName);
        }

        if (request.BranchIds is not null)
            await AssignBranchesAsync(id, new AssignUserBranchesRequest(request.BranchIds, request.DefaultBranchId), ct);

        return await MapDetailAsync(user, ct);
    }

    public async Task<Result> DeactivateAsync(long id, long? updatedBy, CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return Error.NotFound("Users.NotFound", "المستخدم غير موجود");

        var guard = await ValidateActorCanModifyUserAsync(updatedBy, user, ct);
        if (guard.IsFailure) return guard.Error;

        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = updatedBy;
        await userManager.UpdateAsync(user);
        await userManager.UpdateSecurityStampAsync(user);
        await refreshTokens.RevokeAllForUserAsync(id, ct);
        return Result.Success();
    }

    public async Task<Result> ReactivateAsync(long id, long? updatedBy, CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return Error.NotFound("Users.NotFound", "المستخدم غير موجود");

        var guard = await ValidateActorCanModifyUserAsync(updatedBy, user, ct);
        if (guard.IsFailure) return guard.Error;

        user.IsActive = true;
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = updatedBy;
        await userManager.UpdateAsync(user);
        return Result.Success();
    }

    public async Task<Result> ResetPasswordAsync(long id, ResetUserPasswordRequest request, long? updatedBy, CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return Error.NotFound("Users.NotFound", "المستخدم غير موجود");

        var guard = await ValidateActorCanModifyUserAsync(updatedBy, user, ct);
        if (guard.IsFailure) return guard.Error;

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
            return Error.Validation("Users.WeakPassword", "كلمة المرور يجب أن تكون 6 أحرف على الأقل");

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var reset = await userManager.ResetPasswordAsync(user, token, request.NewPassword);
        if (!reset.Succeeded)
        {
            var msg = string.Join("; ", reset.Errors.Select(e => e.Description));
            return Error.Validation("Users.ResetPasswordFailed", msg);
        }

        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = updatedBy;
        await userManager.UpdateAsync(user);
        await userManager.UpdateSecurityStampAsync(user);
        return Result.Success();
    }

    public async Task<Result> AssignBranchesAsync(long id, AssignUserBranchesRequest request, CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return Error.NotFound("Users.NotFound", "المستخدم غير موجود");

        var existing = await db.UserBranches.Where(ub => ub.UserId == id).ToListAsync(ct);
        db.UserBranches.RemoveRange(existing);

        var branchIds = request.BranchIds.Distinct().ToList();
        foreach (var branchId in branchIds)
        {
            db.UserBranches.Add(new UserBranch
            {
                UserId = id,
                BranchId = branchId,
                IsDefault = request.DefaultBranchId.HasValue
                    ? branchId == request.DefaultBranchId
                    : branchIds[0] == branchId,
            });
        }

        if (request.DefaultBranchId.HasValue)
            user.DefaultBranchId = request.DefaultBranchId;

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private async Task<Result<UserDetailDto>> MapDetailAsync(ApplicationUser user, CancellationToken ct)
    {
        var roles = (await userManager.GetRolesAsync(user)).ToList();
        var perms = await permissions.GetPermissionsForRolesAsync(roles, ct);
        if (user.IsGlobalAdmin) perms = Permissions.All.ToList();

        var branches = user.UserBranches
            .Select(ub => new BranchSummaryDto(ub.BranchId, ub.Branch.PublicId, ub.Branch.Code, ub.Branch.Name, ub.IsDefault))
            .ToList();

        return new UserDetailDto(
            user.Id, user.PublicId, user.UserName!, user.Email!, user.FullName, user.FullNameAr,
            user.PhoneNumber, roles, perms, branches, user.IsActive, user.IsGlobalAdmin,
            user.DefaultBranchId, null, user.CreatedAt, user.UpdatedAt);
    }

    private async Task<Result> ValidateActorCanAssignAsync(
        long? actorId,
        UserRole targetRole,
        bool targetIsGlobalAdmin,
        ApplicationUser? targetUser,
        CancellationToken ct)
    {
        if (targetIsGlobalAdmin || targetRole == UserRole.Admin)
        {
            if (!await ActorIsFullAdminAsync(actorId, ct))
                return Error.Forbidden("Users.Forbidden", "لا يمكنك تعيين دور مدير النظام أو صلاحية المدير العام");
        }

        if (targetUser is not null)
        {
            var modGuard = await ValidateActorCanModifyUserAsync(actorId, targetUser, ct);
            if (modGuard.IsFailure) return modGuard.Error;
        }

        return Result.Success();
    }

    private async Task<Result> ValidateActorCanModifyUserAsync(long? actorId, ApplicationUser targetUser, CancellationToken ct)
    {
        if (await ActorIsFullAdminAsync(actorId, ct))
            return Result.Success();

        if (targetUser.IsGlobalAdmin)
            return Error.Forbidden("Users.Forbidden", "لا يمكنك تعديل مدير النظام العام");

        var targetRoles = await userManager.GetRolesAsync(targetUser);
        if (targetRoles.Contains(SystemRoles.Admin))
            return Error.Forbidden("Users.Forbidden", "لا يمكنك تعديل مستخدم بدور مدير النظام");

        return Result.Success();
    }

    private async Task<bool> ActorIsFullAdminAsync(long? actorId, CancellationToken ct)
    {
        if (!actorId.HasValue) return false;
        var actor = await userManager.FindByIdAsync(actorId.Value.ToString());
        if (actor is null || !actor.IsActive) return false;
        if (actor.IsGlobalAdmin) return true;
        var roles = await userManager.GetRolesAsync(actor);
        return roles.Contains(SystemRoles.Admin);
    }
}
