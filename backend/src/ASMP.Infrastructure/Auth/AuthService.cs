using ASMP.Application.Auth;
using ASMP.Domain.Auth;
using ASMP.Domain.Common;
using ASMP.Infrastructure.Identity;
using ASMP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Auth;

internal sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    AsmpDbContext db,
    IJwtTokenService jwt,
    IRefreshTokenService refreshTokens,
    IPermissionService permissions) : IAuthService
{
    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken ct)
    {
        var userResult = await ValidateCredentialsAsync(request.UsernameOrEmail, request.Password, ct);
        if (userResult.IsFailure) return userResult.Error;

        var user = userResult.Value!;
        var branchResult = await ValidateBranchAccessAsync(user, request.BranchId, ct);
        if (branchResult.IsFailure) return branchResult.Error;

        var branchId = branchResult.Value ?? ResolveBranchId(user, request.BranchId);
        return await IssueTokensAsync(user, branchId, ipAddress, ct);
    }

    public async Task<Result<LoginBranchesPreviewDto>> LoginBranchesPreviewAsync(
        LoginBranchesPreviewRequest request, CancellationToken ct)
    {
        var userResult = await ValidateCredentialsAsync(request.UsernameOrEmail, request.Password, ct);
        if (userResult.IsFailure) return userResult.Error;

        var user = userResult.Value!;
        var branches = await GetAccessibleBranchesAsync(user, ct);
        var requires = branches.Count > 1 || (user.IsGlobalAdmin && branches.Count > 0);

        return new LoginBranchesPreviewDto(user.FullName, user.IsGlobalAdmin, requires, branches);
    }

    public async Task<Result<AuthResponse>> SwitchBranchAsync(
        long userId, SwitchBranchRequest request, string? ipAddress, CancellationToken ct)
    {
        var user = await userManager.Users
            .Include(u => u.UserBranches).ThenInclude(ub => ub.Branch)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user is null || !user.IsActive)
            return Error.NotFound("Auth.UserNotFound", "المستخدم غير موجود");

        var branchResult = await ValidateBranchAccessAsync(user, request.BranchId, ct);
        if (branchResult.IsFailure) return branchResult.Error;

        return await IssueTokensAsync(user, branchResult.Value, ipAddress, ct);
    }

    public async Task<Result<AuthResponse>> RefreshTokenAsync(RefreshTokenRequest request, string? ipAddress, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return Error.Validation("Auth.MissingRefreshToken", "رمز التحديث مطلوب");

        var validation = await refreshTokens.ValidateAsync(request.RefreshToken, ct);
        if (validation.IsFailure) return validation.Error;

        var (userInfo, oldToken) = validation.Value!;
        var user = await userManager.Users
            .Include(u => u.UserBranches).ThenInclude(ub => ub.Branch)
            .FirstAsync(u => u.Id == userInfo.Id, ct);

        long? branchId;
        if (request.BranchId.HasValue)
        {
            var branchResult = await ValidateBranchAccessAsync(user, request.BranchId, ct);
            if (branchResult.IsFailure) return branchResult.Error;
            branchId = branchResult.Value;
        }
        else
        {
            branchId = ResolveBranchId(user, null);
            if (!user.IsGlobalAdmin && branchId is null && user.UserBranches.Count > 0)
                return Error.Validation("Auth.BranchRequired", "يجب اختيار الفرع");
        }

        var roles = (await userManager.GetRolesAsync(user)).ToList();
        var perms = await permissions.GetPermissionsForRolesAsync(roles, ct);
        if (user.IsGlobalAdmin) perms = Permissions.All.ToList();

        var (accessToken, accessExpires) = jwt.GenerateAccessToken(
            user.Id, user.UserName!, roles, perms, branchId, user.IsGlobalAdmin);

        var (plainRefresh, newRefreshEntity) = await refreshTokens.CreateAsync(user.Id, ipAddress, ct);
        await refreshTokens.RevokeAsync(oldToken, ipAddress, newRefreshEntity.TokenHash, ct);

        var userDto = (await MapUserDtoAsync(user, branchId, ct)).Value!;
        return new AuthResponse(accessToken, accessExpires, plainRefresh, newRefreshEntity.ExpiresAt, userDto);
    }

    public async Task<Result> LogoutAsync(long userId, LogoutRequest request, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var validation = await refreshTokens.ValidateAsync(request.RefreshToken, ct);
            if (validation.IsSuccess)
                await refreshTokens.RevokeAsync(validation.Value!.token, null, ct: ct);
        }
        else
        {
            await refreshTokens.RevokeAllForUserAsync(userId, ct);
        }
        return Result.Success();
    }

    public async Task<Result<AuthUserDto>> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        var user = new ApplicationUser
        {
            UserName = request.Username.Trim().ToLowerInvariant(),
            Email = request.Email.Trim().ToLowerInvariant(),
            FullName = request.FullName.Trim(),
            DefaultBranchId = request.DefaultBranchId,
            IsActive = true,
            EmailConfirmed = true,
        };

        var create = await userManager.CreateAsync(user, request.Password);
        if (!create.Succeeded)
        {
            var msg = string.Join("; ", create.Errors.Select(e => e.Description));
            return Error.Validation("Auth.CreateFailed", msg);
        }

        await userManager.AddToRoleAsync(user, UserRoleMapper.ToRoleName(request.Role));

        if (request.BranchIds?.Count > 0)
            await AssignBranchesInternalAsync(user, request.BranchIds, request.DefaultBranchId, ct);

        return await MapUserDtoAsync(user, user.DefaultBranchId, ct);
    }

    public async Task<Result<AuthUserDto>> GetCurrentUserAsync(long userId, long? sessionBranchId, CancellationToken ct)
    {
        var user = await userManager.Users
            .Include(u => u.UserBranches).ThenInclude(ub => ub.Branch)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user is null) return Error.NotFound("Auth.UserNotFound", "المستخدم غير موجود");

        var branchId = sessionBranchId ?? ResolveBranchId(user, null);
        return await MapUserDtoAsync(user, branchId, ct);
    }

    public async Task<Result> ChangePasswordAsync(long userId, ChangePasswordRequest request, CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Error.NotFound("Auth.UserNotFound", "المستخدم غير موجود");

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            var msg = string.Join("; ", result.Errors.Select(e => e.Description));
            return Error.Validation("Auth.PasswordChangeFailed", msg);
        }

        await refreshTokens.RevokeAllForUserAsync(userId, ct);
        return Result.Success();
    }

    private async Task<Result<AuthResponse>> IssueTokensAsync(
        ApplicationUser user, long? branchId, string? ipAddress, CancellationToken ct)
    {
        var roles = (await userManager.GetRolesAsync(user)).ToList();
        var perms = await permissions.GetPermissionsForRolesAsync(roles, ct);
        if (user.IsGlobalAdmin)
            perms = Permissions.All.ToList();

        var (accessToken, accessExpires) = jwt.GenerateAccessToken(
            user.Id, user.UserName!, roles, perms, branchId, user.IsGlobalAdmin);

        var (plainRefresh, refreshEntity) = await refreshTokens.CreateAsync(user.Id, ipAddress, ct);
        var userDto = (await MapUserDtoAsync(user, branchId, ct)).Value!;

        return new AuthResponse(accessToken, accessExpires, plainRefresh, refreshEntity.ExpiresAt, userDto);
    }

    private static long? ResolveBranchId(ApplicationUser user, long? requestedBranchId)
    {
        if (user.IsGlobalAdmin)
            return requestedBranchId ?? user.DefaultBranchId;

        if (requestedBranchId.HasValue &&
            user.UserBranches.Any(ub => ub.BranchId == requestedBranchId.Value))
            return requestedBranchId;

        return user.UserBranches.FirstOrDefault(ub => ub.IsDefault)?.BranchId
            ?? user.DefaultBranchId
            ?? user.UserBranches.FirstOrDefault()?.BranchId;
    }

    private async Task<Result<AuthUserDto>> MapUserDtoAsync(ApplicationUser user, long? branchId, CancellationToken ct)
    {
        var roles = (await userManager.GetRolesAsync(user)).ToList();
        var perms = await permissions.GetPermissionsForRolesAsync(roles, ct);
        if (user.IsGlobalAdmin) perms = Permissions.All.ToList();

        var branches = await GetAccessibleBranchesAsync(user, ct);

        return new AuthUserDto(
            user.Id, user.PublicId, user.UserName!, user.Email!, user.FullName, user.FullNameAr,
            roles, perms, branchId, branches, user.IsGlobalAdmin, null);
    }

    private async Task AssignBranchesInternalAsync(
        ApplicationUser user, IReadOnlyList<long> branchIds, long? defaultBranchId, CancellationToken ct)
    {
        foreach (var branchId in branchIds.Distinct())
        {
            db.UserBranches.Add(new UserBranch
            {
                UserId = user.Id,
                BranchId = branchId,
                IsDefault = defaultBranchId.HasValue ? branchId == defaultBranchId : branchIds[0] == branchId,
            });
        }
        if (defaultBranchId.HasValue)
            user.DefaultBranchId = defaultBranchId;
        await db.SaveChangesAsync(ct);
    }

    private async Task<Result<ApplicationUser>> ValidateCredentialsAsync(
        string usernameOrEmail, string password, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(usernameOrEmail) || string.IsNullOrWhiteSpace(password))
            return Error.Validation("Auth.MissingCredentials", "اسم المستخدم وكلمة المرور مطلوبان");

        var key = usernameOrEmail.Trim().ToLowerInvariant();
        var user = await userManager.Users
            .Include(u => u.UserBranches).ThenInclude(ub => ub.Branch)
            .FirstOrDefaultAsync(u => u.UserName == key || u.Email == key, ct);

        if (user is null)
            return Error.Unauthorized("Auth.InvalidCredentials", "بيانات الدخول غير صحيحة");

        if (!user.IsActive)
            return Error.Forbidden("Auth.UserDisabled", "هذا الحساب معطّل");

        var signIn = await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (signIn.IsLockedOut)
            return Error.Forbidden("Auth.UserLocked", "الحساب مقفول مؤقتاً بسبب محاولات فاشلة متعددة");
        if (!signIn.Succeeded)
            return Error.Unauthorized("Auth.InvalidCredentials", "بيانات الدخول غير صحيحة");

        return user;
    }

    private async Task<Result<long?>> ValidateBranchAccessAsync(
        ApplicationUser user, long? branchId, CancellationToken ct)
    {
        if (!branchId.HasValue)
        {
            if (!user.IsGlobalAdmin && user.UserBranches.Count > 0)
                return Error.Validation("Auth.BranchRequired", "يجب اختيار الفرع");
            return (long?)null;
        }

        if (user.IsGlobalAdmin)
        {
            var exists = await db.Branches.AsNoTracking()
                .AnyAsync(b => b.Id == branchId.Value && b.IsActive, ct);
            if (!exists)
                return Error.NotFound("Auth.BranchNotFound", "الفرع غير موجود أو غير نشط");
            return branchId;
        }

        if (!user.UserBranches.Any(ub => ub.BranchId == branchId.Value && ub.Branch.IsActive))
            return Error.Forbidden("Auth.BranchForbidden", "ليس لديك صلاحية على هذا الفرع");

        return branchId;
    }

    private async Task<List<BranchSummaryDto>> GetAccessibleBranchesAsync(ApplicationUser user, CancellationToken ct)
    {
        if (user.IsGlobalAdmin)
        {
            return await db.Branches.AsNoTracking()
                .Where(b => b.IsActive)
                .OrderByDescending(b => b.IsHeadOffice)
                .ThenBy(b => b.Code)
                .Select(b => new BranchSummaryDto(
                    b.Id, b.PublicId, b.Code, b.Name ?? b.Code,
                    user.DefaultBranchId == b.Id))
                .ToListAsync(ct);
        }

        return user.UserBranches
            .Where(ub => ub.Branch.IsActive)
            .OrderByDescending(ub => ub.IsDefault)
            .ThenBy(ub => ub.Branch.Code)
            .Select(ub => new BranchSummaryDto(
                ub.BranchId, ub.Branch.PublicId, ub.Branch.Code, ub.Branch.Name, ub.IsDefault))
            .ToList();
    }
}
