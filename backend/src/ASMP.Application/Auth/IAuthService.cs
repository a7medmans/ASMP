using ASMP.Application.Common;
using ASMP.Domain.Common;

namespace ASMP.Application.Auth;

public interface IAuthService
{
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken ct);
    Task<Result<LoginBranchesPreviewDto>> LoginBranchesPreviewAsync(LoginBranchesPreviewRequest request, CancellationToken ct);
    Task<Result<AuthResponse>> SwitchBranchAsync(long userId, SwitchBranchRequest request, string? ipAddress, CancellationToken ct);
    Task<Result<AuthResponse>> RefreshTokenAsync(RefreshTokenRequest request, string? ipAddress, CancellationToken ct);
    Task<Result> LogoutAsync(long userId, LogoutRequest request, CancellationToken ct);
    Task<Result<AuthUserDto>> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<Result<AuthUserDto>> GetCurrentUserAsync(long userId, long? sessionBranchId, CancellationToken ct);
    Task<Result> ChangePasswordAsync(long userId, ChangePasswordRequest request, CancellationToken ct);
}

public interface IUserManagementService
{
    Task<PagedResult<UserListItemDto>> ListAsync(PagedRequest request, CancellationToken ct);
    Task<Result<UserDetailDto>> GetByIdAsync(long id, CancellationToken ct);
    Task<Result<UserDetailDto>> CreateAsync(CreateUserRequest request, long? createdBy, CancellationToken ct);
    Task<Result<UserDetailDto>> UpdateAsync(long id, UpdateUserRequest request, long? updatedBy, CancellationToken ct);
    Task<Result> DeactivateAsync(long id, long? updatedBy, CancellationToken ct);
    Task<Result> ReactivateAsync(long id, long? updatedBy, CancellationToken ct);
    Task<Result> ResetPasswordAsync(long id, ResetUserPasswordRequest request, long? updatedBy, CancellationToken ct);
    Task<Result> AssignBranchesAsync(long id, AssignUserBranchesRequest request, CancellationToken ct);
}

public interface IBranchManagementService
{
    Task<IReadOnlyList<BranchListItemDto>> ListAsync(CancellationToken ct);
    Task<Result<BranchDetailDto>> GetByIdAsync(long id, CancellationToken ct);
    Task<Result<BranchDetailDto>> CreateAsync(CreateBranchRequest request, CancellationToken ct);
    Task<Result<BranchDetailDto>> UpdateAsync(long id, UpdateBranchRequest request, CancellationToken ct);
    Task<Result> DeactivateAsync(long id, CancellationToken ct);
}

public interface IRolesCatalogService
{
    Task<IReadOnlyList<RoleDto>> ListRolesAsync(CancellationToken ct);
    Task<PermissionMatrixDto> GetPermissionsMatrixAsync(CancellationToken ct);
    Task<Result> UpdateRolePermissionsAsync(
        string roleName,
        UpdateRolePermissionsRequest request,
        IReadOnlyList<string> actorRoles,
        CancellationToken ct);
}

public interface IJwtTokenService
{
    (string token, DateTime expiresAt) GenerateAccessToken(
        long userId,
        string username,
        IReadOnlyList<string> roles,
        IReadOnlyList<string> permissions,
        long? branchId,
        bool isGlobalAdmin);
}

public interface IRefreshTokenService
{
    Task<(string plainToken, RefreshTokenEntity entity)> CreateAsync(long userId, string? ipAddress, CancellationToken ct);
    Task<Result<(ApplicationUserInfo user, RefreshTokenEntity token)>> ValidateAsync(string plainToken, CancellationToken ct);
    Task RevokeAsync(RefreshTokenEntity token, string? ipAddress, string? replacedByHash = null, CancellationToken ct = default);
    Task RevokeAllForUserAsync(long userId, CancellationToken ct);
}

/// <summary>Lightweight user info for refresh token validation (avoids circular deps).</summary>
public sealed record ApplicationUserInfo(
    long Id,
    Guid PublicId,
    string Username,
    string Email,
    string FullName,
    string? FullNameAr,
    bool IsGlobalAdmin,
    long? DefaultBranchId,
    bool IsActive);

public sealed record RefreshTokenEntity(
    long Id,
    long UserId,
    string TokenHash,
    DateTime ExpiresAt,
    DateTime? RevokedAt,
    string? ReplacedByTokenHash);

public interface IPermissionService
{
    Task<IReadOnlyList<string>> GetPermissionsForRolesAsync(IEnumerable<string> roles, CancellationToken ct);
    Task<IReadOnlyList<string>> GetPermissionsForUserAsync(long userId, CancellationToken ct);
    void InvalidateCache();
}

public interface IBranchContext
{
    long? BranchId { get; }
    bool IsGlobalAdmin { get; }
}

public interface ICurrentUser
{
    long? UserId { get; }
    string? Username { get; }
    IReadOnlyList<string> Roles { get; }
    IReadOnlyList<string> Permissions { get; }
    long? BranchId { get; }
    bool IsGlobalAdmin { get; }
    bool IsAuthenticated { get; }
    bool HasPermission(string permission);
}
