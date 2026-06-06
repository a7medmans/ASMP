using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ASMP.Application.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ASMP.Infrastructure.Auth;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "ASMP";
    public string Audience { get; set; } = "asmp-web";
    public string SigningKey { get; set; } = "dev-signing-key-change-me-please-min-32-chars-long-secret-123456";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}

internal sealed class JwtTokenService(IOptions<JwtOptions> options) : IJwtTokenService
{
    private readonly JwtOptions _opts = options.Value;

    public (string token, DateTime expiresAt) GenerateAccessToken(
        long userId,
        string username,
        IReadOnlyList<string> roles,
        IReadOnlyList<string> permissions,
        long? branchId,
        bool isGlobalAdmin)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opts.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(_opts.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, username),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name, username),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat, new DateTimeOffset(now).ToUnixTimeSeconds().ToString()),
            new("is_global_admin", isGlobalAdmin.ToString().ToLowerInvariant()),
        };

        if (branchId.HasValue)
            claims.Add(new Claim("branch_id", branchId.Value.ToString()));

        foreach (var role in roles.Distinct())
            claims.Add(new Claim(ClaimTypes.Role, role));

        foreach (var perm in permissions.Distinct())
            claims.Add(new Claim("permission", perm));

        var token = new JwtSecurityToken(
            issuer: _opts.Issuer,
            audience: _opts.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
