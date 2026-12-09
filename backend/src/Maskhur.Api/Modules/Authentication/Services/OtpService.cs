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

/// <summary>Purpose-bound OTP send/verify (used by the one-time Super Admin setup).</summary>
public class OtpService
{
    private readonly AppDbContext _db;
    private readonly SmsService _sms;
    private readonly OtpSettings _otp;

    public OtpService(AppDbContext db, SmsService sms, IOptions<OtpSettings> otp)
    {
        _db = db;
        _sms = sms;
        _otp = otp.Value;
    }

    public async Task<OtpSentDto> SendAsync(string phone, string purpose, string messageLabel, CancellationToken ct)
    {
        var since = DateTime.UtcNow.AddSeconds(-_otp.ResendSeconds);
        if (await _db.OtpRequests.AnyAsync(o => o.PhoneNumber == phone && o.Purpose == purpose && o.CreatedAt > since, ct))
            throw new AppException("Please wait before requesting another code.", StatusCodes.Status429TooManyRequests, "otp_throttled");

        var fixedCode = !string.IsNullOrWhiteSpace(_otp.StaticCode);
        var code = fixedCode ? _otp.StaticCode.Trim() : OtpHelper.GenerateCode(_otp.Length);
        _db.OtpRequests.Add(new OtpRequest
        {
            PhoneNumber = phone,
            Purpose = purpose,
            CodeHash = OtpHelper.Hash(code, phone, _otp.Pepper),
            ExpiresAt = DateTime.UtcNow.AddMinutes(_otp.ExpiryMinutes)
        });
        await _db.SaveChangesAsync(ct);

        if (fixedCode) return new OtpSentDto { ExpiresInSeconds = _otp.ExpiryMinutes * 60, ResendAfterSeconds = _otp.ResendSeconds };
        await _sms.SendAsync(phone, $"Your MASKHŪR {messageLabel} code is {code}. It expires in {_otp.ExpiryMinutes} minutes.", ct);
        return new OtpSentDto { ExpiresInSeconds = _otp.ExpiryMinutes * 60, ResendAfterSeconds = _otp.ResendSeconds };
    }

    /// <summary>Verifies and consumes the latest unused code for this phone + purpose.</summary>
    public async Task VerifyAsync(string phone, string code, string purpose, CancellationToken ct)
    {
        var otp = await _db.OtpRequests
            .Where(o => o.PhoneNumber == phone && o.Purpose == purpose && !o.IsUsed && o.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(ct)
            ?? throw new BadRequestException("Invalid or expired code.");

        if (otp.Attempts >= _otp.MaxAttempts)
            throw new AppException("Too many attempts. Request a new code.", StatusCodes.Status429TooManyRequests, "otp_locked");

        otp.Attempts++;
        if (!OtpHelper.Verify(code, phone, _otp.Pepper, otp.CodeHash))
        {
            await _db.SaveChangesAsync(ct);
            throw new BadRequestException("Invalid or expired code.");
        }

        otp.IsUsed = true;
        await _db.SaveChangesAsync(ct);
    }
}
