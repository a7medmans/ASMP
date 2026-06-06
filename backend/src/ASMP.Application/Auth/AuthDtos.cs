using ASMP.Domain.Auth;

namespace ASMP.Application.Auth;

public sealed record LoginRequest(string UsernameOrEmail, string Password, long? BranchId = null);

public sealed record RegisterRequest(
    string Username,
    string Email,
    string FullName,
    string Password,
    UserRole Role = UserRole.Cashier,
    long? DefaultBranchId = null,
    IReadOnlyList<long>? BranchIds = null);

public sealed record RefreshTokenRequest(string RefreshToken, long? BranchId = null);

public sealed record LoginBranchesPreviewRequest(string UsernameOrEmail, string Password);

public sealed record LoginBranchesPreviewDto(
    string FullName,
    bool IsGlobalAdmin,
    bool RequiresBranchSelection,
    IReadOnlyList<BranchSummaryDto> Branches);

public sealed record SwitchBranchRequest(long? BranchId);

public sealed record LogoutRequest(string? RefreshToken);

public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    AuthUserDto User);

public sealed record AuthUserDto(
    long Id,
    Guid PublicId,
    string Username,
    string Email,
    string FullName,
    string? FullNameAr,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    long? BranchId,
    IReadOnlyList<BranchSummaryDto> Branches,
    bool IsGlobalAdmin,
    DateTime? LastLoginAt);

public sealed record BranchSummaryDto(long Id, Guid PublicId, string Code, string Name, bool IsDefault);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record UserListItemDto(
    long Id,
    Guid PublicId,
    string Username,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles,
    bool IsActive,
    bool IsGlobalAdmin,
    long? DefaultBranchId,
    DateTime? LastLoginAt,
    DateTime CreatedAt);

public sealed record UserDetailDto(
    long Id,
    Guid PublicId,
    string Username,
    string Email,
    string FullName,
    string? FullNameAr,
    string? Phone,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<BranchSummaryDto> Branches,
    bool IsActive,
    bool IsGlobalAdmin,
    long? DefaultBranchId,
    DateTime? LastLoginAt,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record CreateUserRequest(
    string Username,
    string Email,
    string FullName,
    string Password,
    string? FullNameAr,
    string? Phone,
    UserRole Role,
    long? DefaultBranchId,
    IReadOnlyList<long>? BranchIds,
    bool IsGlobalAdmin = false);

public sealed record UpdateUserRequest(
    string Email,
    string FullName,
    string? FullNameAr,
    string? Phone,
    UserRole Role,
    long? DefaultBranchId,
    IReadOnlyList<long>? BranchIds,
    bool IsActive,
    bool IsGlobalAdmin);

public sealed record AssignUserBranchesRequest(IReadOnlyList<long> BranchIds, long? DefaultBranchId);

public sealed record ResetUserPasswordRequest(string NewPassword);

public sealed record BranchListItemDto(
    long Id,
    Guid PublicId,
    string Code,
    string Name,
    string? NameAr,
    bool IsHeadOffice,
    bool IsActive,
    int ActiveUserCount);

public sealed record BranchDetailDto(
    long Id,
    Guid PublicId,
    string Code,
    string Name,
    string? NameAr,
    bool IsHeadOffice,
    bool IsActive,
    DateTime CreatedAt);

public sealed record CreateBranchRequest(
    string Code,
    string Name,
    string? NameAr,
    bool IsHeadOffice = false);

public sealed record UpdateBranchRequest(
    string Name,
    string? NameAr,
    bool IsHeadOffice,
    bool IsActive);

public sealed record RoleDto(string Name, string? NameAr, string? Description, int PermissionCount = 0);

public sealed record PermissionMatrixDto(
    IReadOnlyList<RoleDto> Roles,
    IReadOnlyList<PermissionMatrixRowDto> Rows);

public sealed record PermissionMatrixRowDto(
    string Code,
    string LabelAr,
    string Module,
    string ModuleLabelAr,
    IReadOnlyDictionary<string, bool> RoleAccess);

public sealed record UpdateRolePermissionsRequest(IReadOnlyList<string> PermissionCodes);
