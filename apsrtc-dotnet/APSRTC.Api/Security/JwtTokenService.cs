using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using APSRTC.Api.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace APSRTC.Api.Security;

public sealed class JwtSettings
{
    public string Secret { get; set; } = string.Empty;
    public int TokenLifetimeHours { get; set; } = 24;
    public int PasswordResetLifetimeMinutes { get; set; } = 10;
}

public interface IJwtTokenService
{
    string GenerateLoginToken(UserResponseDto user);
    string GeneratePasswordResetToken(string email, string purpose);
    ClaimsPrincipal? ValidateRawToken(string token, bool validateLifetime = true);
}

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtSettings _settings;
    private readonly SymmetricSecurityKey _key;

    public JwtTokenService(IOptions<JwtSettings> options)
    {
        _settings = options.Value;

        if (!IsStrong(_settings.Secret))
        {
            throw new InvalidOperationException("JWT secret is missing/weak. Use at least 32 bytes.");
        }

        _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Secret));
    }

    public string GenerateLoginToken(UserResponseDto user)
    {
        var role = user.Category.ToUpperInvariant();
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(ClaimTypes.NameIdentifier, user.Id),
            // Keep custom claim for compatibility with existing frontend/backend checks.
            new("role", role),
            // Add standard role claim so [Authorize(Roles = "...")] always works.
            new(ClaimTypes.Role, role)
        };

        var creds = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(_settings.TokenLifetimeHours),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GeneratePasswordResetToken(string email, string purpose)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, email),
            new("purpose", purpose)
        };

        var creds = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_settings.PasswordResetLifetimeMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public ClaimsPrincipal? ValidateRawToken(string token, bool validateLifetime = true)
    {
        var handler = new JwtSecurityTokenHandler();
        try
        {
            var principal = handler.ValidateToken(
                token,
                new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = _key,
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateLifetime = validateLifetime,
                    RoleClaimType = "role",
                    NameClaimType = JwtRegisteredClaimNames.Sub,
                    ClockSkew = TimeSpan.Zero
                },
                out _);

            return principal;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsStrong(string? secret)
        => !string.IsNullOrWhiteSpace(secret) && Encoding.UTF8.GetByteCount(secret) >= 32;
}