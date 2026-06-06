using System.Security.Cryptography;
using System.Text;
using ASMP.Application.Auth;
using ASMP.Domain.Common;
using ASMP.Infrastructure.Identity;
using ASMP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ASMP.Infrastructure.Auth;

internal sealed class RefreshTokenService(AsmpDbContext db, IOptions<JwtOptions> jwtOptions) : IRefreshTokenService
{
    private readonly JwtOptions _opts = jwtOptions.Value;

    public async Task<(string plainToken, RefreshTokenEntity entity)> CreateAsync(
        long userId, string? ipAddress, CancellationToken ct)
    {
        var plain = GenerateSecureToken();
        var hash = HashToken(plain);
        var expires = DateTime.UtcNow.AddDays(_opts.RefreshTokenDays);

        var entity = new RefreshToken
        {
            UserId = userId,
            TokenHash = hash,
            ExpiresAt = expires,
            CreatedByIp = ipAddress,
        };
        db.RefreshTokens.Add(entity);
        await db.SaveChangesAsync(ct);

        return (plain, ToEntity(entity));
    }

    public async Task<Result<(ApplicationUserInfo user, RefreshTokenEntity token)>> ValidateAsync(
        string plainToken, CancellationToken ct)
    {
        var hash = HashToken(plainToken);
        var token = await db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (token is null || !token.IsActive)
            return Error.Unauthorized("Auth.InvalidRefreshToken", "رمز التحديث غير صالح أو منتهي");

        if (!token.User.IsActive)
            return Error.Forbidden("Auth.UserDisabled", "هذا الحساب معطّل");

        var user = new ApplicationUserInfo(
            token.User.Id, token.User.PublicId, token.User.UserName!,
            token.User.Email!, token.User.FullName, token.User.FullNameAr,
            token.User.IsGlobalAdmin, token.User.DefaultBranchId, token.User.IsActive);

        return (user, ToEntity(token));
    }

    public async Task RevokeAsync(RefreshTokenEntity token, string? ipAddress, string? replacedByHash = null, CancellationToken ct = default)
    {
        var entity = await db.RefreshTokens.FindAsync([token.Id], ct);
        if (entity is null || entity.IsRevoked) return;
        entity.RevokedAt = DateTime.UtcNow;
        entity.RevokedByIp = ipAddress;
        entity.ReplacedByTokenHash = replacedByHash;
        await db.SaveChangesAsync(ct);
    }

    public async Task RevokeAllForUserAsync(long userId, CancellationToken ct)
    {
        var tokens = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(ct);
        foreach (var t in tokens)
            t.RevokedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    private static string GenerateSecureToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }

    internal static string HashToken(string plain)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(plain));
        return Convert.ToBase64String(bytes);
    }

    private static RefreshTokenEntity ToEntity(RefreshToken t) =>
        new(t.Id, t.UserId, t.TokenHash, t.ExpiresAt, t.RevokedAt, t.ReplacedByTokenHash);
}
