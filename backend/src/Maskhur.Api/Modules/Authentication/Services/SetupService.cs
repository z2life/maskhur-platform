using Maskhur.Api.Common;
using Maskhur.Api.Config;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Authentication.Dtos;
using Maskhur.Api.Modules.Audit.Services;
using Maskhur.Api.Modules.Roles.Models;
using Maskhur.Api.Modules.Users.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Maskhur.Api.Modules.Authentication.Services;

/// <summary>
/// One-time bootstrap of the first Super Admin. No token is needed (nobody can log in yet),
/// so the protection is: (1) phone OTP, (2) optional Setup:AllowedPhoneNumber, (3) the endpoint
/// closes forever as soon as one Super Admin exists.
/// </summary>
public class SetupService
{
    private const string Purpose = "setup";
    private const string RoleName = "Super Admin";

    private readonly AppDbContext _db;
    private readonly OtpService _otp;
    private readonly AuditService _audit;
    private readonly SecuritySettings _security;
    private readonly SetupSettings _setup;

    public SetupService(AppDbContext db, OtpService otp, AuditService audit,
        IOptions<SecuritySettings> security, IOptions<SetupSettings> setup)
    {
        _db = db;
        _otp = otp;
        _audit = audit;
        _security = security.Value;
        _setup = setup.Value;
    }

    public async Task<SetupStatusDto> GetStatus(CancellationToken ct) =>
        new() { SuperAdminExists = await SuperAdminExists(ct) };

    public async Task<OtpSentDto> RequestOtp(SetupOtpRequestDto request, CancellationToken ct)
    {
        await EnsureSetupOpen(ct);
        var phone = PhoneHelper.Normalize(request.PhoneNumber, _security.DefaultCountryCode);
        EnsurePhoneAllowed(phone);
        return await _otp.SendAsync(phone, Purpose, "setup", ct);
    }

    public async Task<SuperAdminCreatedDto> CreateSuperAdmin(CreateSuperAdminDto request, CancellationToken ct)
    {
        await EnsureSetupOpen(ct);
        var phone = PhoneHelper.Normalize(request.PhoneNumber, _security.DefaultCountryCode);
        EnsurePhoneAllowed(phone);
        PasswordPolicy.Enforce(request.Password);

        await _otp.VerifyAsync(phone, request.Code, Purpose, ct);

        // Re-check after OTP verification (another request may have finished first).
        await EnsureSetupOpen(ct);

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == RoleName, ct)
                   ?? throw new AppException(
                       "Roles are not seeded yet. Set Seed:Enabled=true once so roles/permissions are created, then retry.", 503, "not_seeded");

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.StaffUsers.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("A user with this email already exists.");

        var user = new StaffUser
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PhoneNumber = phone,
            PasswordHash = PasswordHelper.Hash(request.Password),
            IsActive = true,
            MustChangePassword = false
        };
        _db.StaffUsers.Add(user);
        _db.UserRoles.Add(new UserRole { StaffUserId = user.Id, RoleId = role.Id });
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync("setup.super_admin_created", nameof(StaffUser), user.Id,
            newValues: new { user.Email, user.FullName }, ct: ct);

        return new SuperAdminCreatedDto { Id = user.Id, Email = user.Email, FullName = user.FullName };
    }

    private async Task<bool> SuperAdminExists(CancellationToken ct) =>
        await (from ur in _db.UserRoles
               join r in _db.Roles on ur.RoleId equals r.Id
               where r.Name == RoleName
               select ur.Id).AnyAsync(ct);

    private async Task EnsureSetupOpen(CancellationToken ct)
    {
        if (await SuperAdminExists(ct))
            throw new ForbiddenException("Setup is already completed.");
    }

    private void EnsurePhoneAllowed(string phone)
    {
        if (string.IsNullOrWhiteSpace(_setup.AllowedPhoneNumber)) return;
        var allowed = PhoneHelper.Normalize(_setup.AllowedPhoneNumber, _security.DefaultCountryCode);
        if (phone != allowed) throw new ForbiddenException("This phone number is not allowed to run setup.");
    }
}
