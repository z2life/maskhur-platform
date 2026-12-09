using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Maskhur.Api.Config;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Maskhur.Api.Helpers;

public class JwtHelper
{
    private readonly JwtSettings _settings;
    private readonly SymmetricSecurityKey _key;

    public JwtHelper(IOptions<JwtSettings> options)
    {
        _settings = options.Value;
        _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
    }

    public (string Token, DateTime ExpiresAt) CreateToken(IEnumerable<Claim> claims, TimeSpan lifetime)
    {
        var now = DateTime.UtcNow;
        var expires = now.Add(lifetime);
        var jwt = new JwtSecurityToken(_settings.Issuer, _settings.Audience, claims, now, expires,
            new SigningCredentials(_key, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(jwt), expires);
    }

    public ClaimsPrincipal? Validate(string token)
    {
        try
        {
            var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
            return handler.ValidateToken(token, BuildValidationParameters(_settings), out _);
        }
        catch
        {
            return null;
        }
    }

    public static TokenValidationParameters BuildValidationParameters(JwtSettings s) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = s.Issuer,
        ValidateAudience = true,
        ValidAudience = s.Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(s.Key)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30)
    };
}
