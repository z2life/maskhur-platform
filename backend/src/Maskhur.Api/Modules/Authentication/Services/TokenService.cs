using System.Security.Claims;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Config;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Authentication.Dtos;
using Maskhur.Api.Modules.Authentication.Models;
using Maskhur.Api.Modules.Members.Models;
using Maskhur.Api.Modules.Users.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Maskhur.Api.Modules.Authentication.Services;

/// <summary>Creates access + refresh tokens (refresh tokens rotate and are stored hashed).</summary>
public class TokenService
{
    private readonly AppDbContext _db;
    private readonly JwtHelper _jwt;
    private readonly JwtSettings _settings;

    public TokenService(AppDbContext db, JwtHelper jwt, IOptions<JwtSettings> settings)
    {
        _db = db;
        _jwt = jwt;
        _settings = settings.Value;
    }

    public Task<AuthTokenDto> IssueForMemberAsync(Member member, string? device, CancellationToken ct)
    {
        var claims = new List<Claim>
        {
            new(ClaimNames.Sub, member.Id.ToString()),
            new(ClaimNames.TokenType, "member"),
            new("jti", Guid.NewGuid().ToString())
        };
        return BuildAsync(claims, "member", member.Id, TimeSpan.FromDays(_settings.RefreshTokenDays), device, ct);
    }

    public async Task<AuthTokenDto> IssueForStaffAsync(StaffUser user, string? device, CancellationToken ct)
    {
        var permissions = await (
            from ur in _db.UserRoles
            where ur.StaffUserId == user.Id
            join rp in _db.RolePermissions on ur.RoleId equals rp.RoleId
            join p in _db.Permissions on rp.PermissionId equals p.Id
            select p.Code).Distinct().ToListAsync(ct);

        var branchIds = await _db.StaffBranchAssignments
            .Where(a => a.StaffUserId == user.Id).Select(a => a.BranchId).ToListAsync(ct);

        var claims = new List<Claim>
        {
            new(ClaimNames.Sub, user.Id.ToString()),
            new(ClaimNames.TokenType, "staff"),
            new("jti", Guid.NewGuid().ToString())
        };
        if (user.BusinessId.HasValue) claims.Add(new Claim(ClaimNames.BusinessId, user.BusinessId.Value.ToString()));
        claims.AddRange(branchIds.Select(b => new Claim(ClaimNames.BranchId, b.ToString())));
        claims.AddRange(permissions.Select(p => new Claim(ClaimNames.Permission, p)));

        return await BuildAsync(claims, "staff", user.Id, TimeSpan.FromHours(_settings.StaffRefreshTokenHours), device, ct);
    }

    public async Task<AuthTokenDto> RefreshAsync(string rawToken, string userType, CancellationToken ct)
    {
        var hash = TokenHelper.Sha256(rawToken);
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct)
                     ?? throw new UnauthorizedException("Invalid refresh token.");

        if (stored.UserType != userType) throw new UnauthorizedException("Invalid refresh token.");

        if (stored.RevokedAt is not null)
        {
            // Reuse of a rotated token => assume theft, kill every active session of this subject.
            var active = await _db.RefreshTokens
                .Where(t => t.SubjectId == stored.SubjectId && t.RevokedAt == null).ToListAsync(ct);
            foreach (var t in active) t.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
            throw new UnauthorizedException("Refresh token was already used.");
        }

        if (stored.ExpiresAt < DateTime.UtcNow) throw new UnauthorizedException("Refresh token expired.");

        stored.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        if (userType == "member")
        {
            var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == stored.SubjectId, ct);
            if (member is null || member.Status != MemberStatus.Active) throw new UnauthorizedException("Account is not active.");
            return await IssueForMemberAsync(member, stored.DeviceInfo, ct);
        }

        var staff = await _db.StaffUsers.FirstOrDefaultAsync(u => u.Id == stored.SubjectId, ct);
        if (staff is null || !staff.IsActive) throw new UnauthorizedException("Account is not active.");
        return await IssueForStaffAsync(staff, stored.DeviceInfo, ct);
    }

    public async Task RevokeAsync(string rawToken, CancellationToken ct)
    {
        var hash = TokenHelper.Sha256(rawToken);
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is { RevokedAt: null })
        {
            stored.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }
    }

    /// <summary>Short-lived purpose token ("registration" after OTP for a new member, "mfa" after staff password).</summary>
    public string CreateShortLivedToken(string purpose, string subject, TimeSpan lifetime)
    {
        var claims = new[] { new Claim(ClaimNames.Sub, subject), new Claim(ClaimNames.TokenType, purpose) };
        return _jwt.CreateToken(claims, lifetime).Token;
    }

    public string? ValidateShortLivedToken(string token, string purpose)
    {
        var principal = _jwt.Validate(token);
        if (principal is null) return null;
        if (principal.FindFirst(ClaimNames.TokenType)?.Value != purpose) return null;
        return principal.FindFirst(ClaimNames.Sub)?.Value;
    }

    private async Task<AuthTokenDto> BuildAsync(List<Claim> claims, string userType, Guid subjectId,
        TimeSpan refreshLifetime, string? device, CancellationToken ct)
    {
        var (access, expires) = _jwt.CreateToken(claims, TimeSpan.FromMinutes(_settings.AccessTokenMinutes));
        var raw = TokenHelper.GenerateSecureToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserType = userType,
            SubjectId = subjectId,
            TokenHash = TokenHelper.Sha256(raw),
            ExpiresAt = DateTime.UtcNow.Add(refreshLifetime),
            DeviceInfo = device
        });
        await _db.SaveChangesAsync(ct);

        return new AuthTokenDto
        {
            AccessToken = access,
            RefreshToken = raw,
            ExpiresInSeconds = (int)(expires - DateTime.UtcNow).TotalSeconds,
            TokenType = "Bearer"
        };
    }
}
