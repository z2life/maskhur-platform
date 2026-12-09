using Maskhur.Api.Common;
using Maskhur.Api.Config;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Authentication.Dtos;
using Maskhur.Api.Modules.Authentication.Models;
using Maskhur.Api.Modules.CardNotifications.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Maskhur.Api.Modules.Authentication.Services;

/// <summary>Customer (member) authentication: mobile number + OTP.</summary>
public class AuthService
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokens;
    private readonly SmsService _sms;
    private readonly OtpSettings _otp;
    private readonly SecuritySettings _security;

    public AuthService(AppDbContext db, TokenService tokens, SmsService sms,
        IOptions<OtpSettings> otp, IOptions<SecuritySettings> security)
    {
        _db = db;
        _tokens = tokens;
        _sms = sms;
        _otp = otp.Value;
        _security = security.Value;
    }

    public async Task<OtpSentDto> RequestOtp(OtpRequestDto request, CancellationToken ct)
    {
        var phone = PhoneHelper.Normalize(request.PhoneNumber, _security.DefaultCountryCode);

        var since = DateTime.UtcNow.AddSeconds(-_otp.ResendSeconds);
        if (await _db.OtpRequests.AnyAsync(o => o.PhoneNumber == phone && o.CreatedAt > since, ct))
            throw new AppException("Please wait before requesting another code.", StatusCodes.Status429TooManyRequests, "otp_throttled");

        var fixedCode = !string.IsNullOrWhiteSpace(_otp.StaticCode);
        var code = fixedCode ? _otp.StaticCode.Trim() : OtpHelper.GenerateCode(_otp.Length);
        _db.OtpRequests.Add(new OtpRequest
        {
            PhoneNumber = phone,
            Purpose = "login",   // purpose is fixed server-side; clients cannot mint "setup" codes
            CodeHash = OtpHelper.Hash(code, phone, _otp.Pepper),
            ExpiresAt = DateTime.UtcNow.AddMinutes(_otp.ExpiryMinutes)
        });
        await _db.SaveChangesAsync(ct);

        if (fixedCode) return new OtpSentDto { ExpiresInSeconds = _otp.ExpiryMinutes * 60, ResendAfterSeconds = _otp.ResendSeconds };
        await _sms.SendAsync(phone, $"Your MASKHŪR verification code is {code}. It expires in {_otp.ExpiryMinutes} minutes.", ct);

        return new OtpSentDto { ExpiresInSeconds = _otp.ExpiryMinutes * 60, ResendAfterSeconds = _otp.ResendSeconds };
    }

    public Task<OtpSentDto> ResendOtp(OtpRequestDto request, CancellationToken ct) => RequestOtp(request, ct);

    public async Task<AuthTokenDto> VerifyOtp(VerifyOtpDto request, CancellationToken ct)
    {
        var phone = PhoneHelper.Normalize(request.PhoneNumber, _security.DefaultCountryCode);

        var otp = await _db.OtpRequests
            .Where(o => o.PhoneNumber == phone && !o.IsUsed && o.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(ct)
            ?? throw new BadRequestException("Invalid or expired code.");

        if (otp.Attempts >= _otp.MaxAttempts)
            throw new AppException("Too many attempts. Request a new code.", StatusCodes.Status429TooManyRequests, "otp_locked");

        otp.Attempts++;
        if (!OtpHelper.Verify(request.Code, phone, _otp.Pepper, otp.CodeHash))
        {
            await _db.SaveChangesAsync(ct);
            throw new BadRequestException("Invalid or expired code.");
        }

        otp.IsUsed = true;
        await _db.SaveChangesAsync(ct);

        var member = await _db.Members.FirstOrDefaultAsync(m => m.PhoneNumber == phone, ct);
        if (member is null)
        {
            // Verified phone, but no profile yet: client continues with POST /members/register.
            return new AuthTokenDto
            {
                IsNewMember = true,
                RegistrationToken = _tokens.CreateShortLivedToken("registration", phone, TimeSpan.FromMinutes(15))
            };
        }

        if (member.Status != MemberStatus.Active) throw new ForbiddenException("Account is not active.");
        return await _tokens.IssueForMemberAsync(member, request.DeviceId, ct);
    }

    public Task<AuthTokenDto> RefreshToken(RefreshTokenDto request, CancellationToken ct) =>
        _tokens.RefreshAsync(request.RefreshToken, "member", ct);

    public Task Logout(LogoutDto request, CancellationToken ct) =>
        _tokens.RevokeAsync(request.RefreshToken, ct);
}
