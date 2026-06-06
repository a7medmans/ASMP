using Microsoft.AspNetCore.Identity;

namespace ASMP.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<long>
{
    public Guid PublicId { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = default!;
    public string? FullNameAr { get; set; }
    public long? DefaultBranchId { get; set; }
    public bool IsGlobalAdmin { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public long? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public long? UpdatedBy { get; set; }

    public Branch? DefaultBranch { get; set; }
    public ICollection<UserBranch> UserBranches { get; set; } = [];
    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];
}

public sealed class ApplicationRole : IdentityRole<long>
{
    public string? NameAr { get; set; }
    public string? Description { get; set; }
    public bool IsSystem { get; set; }
}

public sealed class Branch
{
    public long Id { get; set; }
    public Guid PublicId { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string? NameAr { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsHeadOffice { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<UserBranch> UserBranches { get; set; } = [];
}

public sealed class UserBranch
{
    public long UserId { get; set; }
    public long BranchId { get; set; }
    public bool IsDefault { get; set; }
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = default!;
    public Branch Branch { get; set; } = default!;
}

public sealed class RefreshToken
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string TokenHash { get; set; } = default!;
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedByIp { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevokedByIp { get; set; }
    public string? ReplacedByTokenHash { get; set; }

    public ApplicationUser User { get; set; } = default!;

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsRevoked => RevokedAt.HasValue;
    public bool IsActive => !IsRevoked && !IsExpired;
}

public sealed class Permission
{
    public int Id { get; set; }
    public string Code { get; set; } = default!;
    public string Module { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string? NameAr { get; set; }
}

public sealed class RolePermission
{
    public long RoleId { get; set; }
    public int PermissionId { get; set; }

    public ApplicationRole Role { get; set; } = default!;
    public Permission Permission { get; set; } = default!;
}
