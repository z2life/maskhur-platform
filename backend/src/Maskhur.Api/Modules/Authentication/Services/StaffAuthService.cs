using Maskhur.Api.Common;
using Maskhur.Api.Config;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Authentication.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OtpNet;

namespace Maskhur.Api.Modules.Authentication.Services;

/// <summary>Internal staff authentication: email + password, then TOTP MFA.</summary>
public class StaffAuthService
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokens;
    private readonly SecuritySettings _security;

    public StaffAuthService(AppDbContext db, TokenService tokens, IOptions<SecuritySettings> security)
    {
        _db = db;
        _tokens = tokens;
        _security = security.Value;
    }

    public async Task<StaffLoginResultDto> Login(StaffLoginDto request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.StaffUsers.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is null || !user.IsActive) throw new UnauthorizedException("Invalid credentials.");

        if (user.LockoutEnd > DateTime.UtcNow)
            throw new AppException("Account temporarily locked. Try again later.", 423, "locked");

        if (!PasswordHelper.Verify(request.Password, user.PasswordHash))
        {
            RegisterFailure(user);
            await _db.SaveChangesAsync(ct);
            throw new UnauthorizedException("Invalid credentials.");
        }

        user.FailedLoginCount = 0;
        user.LockoutEnd = null;

        if (user.MfaEnabled)
        {
            await _db.SaveChangesAsync(ct);
            return new StaffLoginResultDto
            {
                MfaRequired = true,
                MfaToken = _tokens.CreateShortLivedToken("mfa", user.Id.ToString(), TimeSpan.FromMinutes(5))
            };
        }

        // TODO (security): in production require MFA enrolment before issuing tokens.
        user.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return new StaffLoginResultDto { Tokens = await _tokens.IssueForStaffAsync(user, null, ct) };
    }

    public async Task<AuthTokenDto> VerifyMfa(StaffMfaVerifyDto request, CancellationToken ct)
    {
        var subject = _tokens.ValidateShortLivedToken(request.MfaToken, "mfa")
                      ?? throw new UnauthorizedException("MFA session expired. Please log in again.");
        var userId = Guid.Parse(subject);

        var user = await _db.StaffUsers.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null || !user.IsActive || string.IsNullOrEmpty(user.MfaSecret))
            throw new UnauthorizedException("Invalid credentials.");

        var totp = new Totp(Base32Encoding.ToBytes(user.MfaSecret));
        if (!totp.VerifyTotp(request.Code, out _, VerificationWindow.RfcSpecifiedNetworkDelay))
        {
            RegisterFailure(user);
            await _db.SaveChangesAsync(ct);
            throw new UnauthorizedException("Invalid verification code.");
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return await _tokens.IssueForStaffAsync(user, null, ct);
    }

    public Task<AuthTokenDto> RefreshToken(RefreshTokenDto request, CancellationToken ct) =>
        _tokens.RefreshAsync(request.RefreshToken, "staff", ct);

    public Task Logout(LogoutDto request, CancellationToken ct) =>
        _tokens.RevokeAsync(request.RefreshToken, ct);

    private void RegisterFailure(Maskhur.Api.Modules.Users.Models.StaffUser user)
    {
        user.FailedLoginCount++;
        if (user.FailedLoginCount >= _security.MaxFailedLogins)
        {
            user.LockoutEnd = DateTime.UtcNow.AddMinutes(_security.LockoutMinutes);
            user.FailedLoginCount = 0;
        }
    }
}
