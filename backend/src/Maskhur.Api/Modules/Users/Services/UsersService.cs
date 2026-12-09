using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Audit.Services;
using Maskhur.Api.Modules.Roles.Models;
using Maskhur.Api.Modules.Staff.Models;
using Maskhur.Api.Modules.Users.Dtos;
using Maskhur.Api.Modules.Users.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Users.Services;

/// <summary>Staff users (admin, finance, cashier...). Credentials are created by a Super Admin only.</summary>
public class UsersService
{
    private const string SuperAdminRole = "Super Admin";

    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;
    private readonly AuditService _audit;

    public UsersService(AppDbContext db, CurrentUser currentUser, AuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    // POST /api/v1/admin/users
    public async Task<StaffUserDto> CreateUser(CreateStaffUserDto request, CancellationToken ct)
    {
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Id == request.RoleId, ct)
                   ?? throw new BadRequestException("Role not found.");

        if (role.Name == "Member") throw new BadRequestException("Members register themselves; they are not staff users.");
        if (role.Name == SuperAdminRole && !await CallerIsSuperAdmin(ct))
            throw new ForbiddenException("Only a Super Admin can create another Super Admin.");

        var email = request.Email.Trim().ToLowerInvariant();
        if (!System.Net.Mail.MailAddress.TryCreate(email, out _)) throw new BadRequestException("Invalid email address.");
        if (await _db.StaffUsers.AnyAsync(u => u.Email == email, ct)) throw new ConflictException("A user with this email already exists.");

        if (request.BranchId.HasValue)
        {
            var branch = await _db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.BranchId, ct)
                         ?? throw new BadRequestException("Branch not found.");
            if (request.BusinessId.HasValue && branch.BusinessId != request.BusinessId)
                throw new BadRequestException("Branch does not belong to this business.");
        }

        string password;
        string? generated = null;
        if (string.IsNullOrWhiteSpace(request.Password))
        {
            password = generated = PasswordHelper.GenerateTemporary();
        }
        else
        {
            PasswordPolicy.Enforce(request.Password);
            password = request.Password;
        }

        var phone = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : PhoneHelper.Normalize(request.PhoneNumber);
        if (phone is not null && await _db.StaffUsers.AnyAsync(u => u.PhoneNumber == phone, ct))
            throw new ConflictException("Another user already has this phone number.");

        var user = new StaffUser
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PhoneNumber = phone,
            PasswordHash = PasswordHelper.Hash(password),
            IsActive = true,
            MustChangePassword = generated is not null,
            BusinessId = request.BusinessId
        };
        _db.StaffUsers.Add(user);
        _db.UserRoles.Add(new UserRole { StaffUserId = user.Id, RoleId = role.Id, BusinessId = request.BusinessId, BranchId = request.BranchId });
        if (request.BranchId.HasValue)
            _db.StaffBranchAssignments.Add(new StaffBranchAssignment { StaffUserId = user.Id, BranchId = request.BranchId.Value });
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync("users.created", nameof(StaffUser), user.Id,
            newValues: new { user.Email, Role = role.Name, user.BusinessId }, ct: ct);

        var dto = ToDto(user);
        dto.TemporaryPassword = generated;
        return dto;
    }

    // GET /api/v1/admin/users
    public async Task<PagedResult<StaffUserDto>> ListUsers(PagedQuery query, CancellationToken ct)
    {
        var q = _db.StaffUsers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(u => u.FullName.Contains(s) || u.Email.Contains(s));
        }
        return await q.OrderByDescending(u => u.CreatedAt).Select(u => new StaffUserDto
        {
            Id = u.Id, FullName = u.FullName, Email = u.Email, PhoneNumber = u.PhoneNumber,
            IsActive = u.IsActive, MfaEnabled = u.MfaEnabled, BusinessId = u.BusinessId, CreatedAt = u.CreatedAt
        }).ToPagedAsync(query, ct);
    }

    // GET /api/v1/admin/users/{id}
    public async Task<StaffUserDto> GetUser(Guid id, CancellationToken ct) =>
        ToDto(await _db.StaffUsers.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct)
              ?? throw new NotFoundException("User not found."));

    // PUT /api/v1/admin/users/{id}
    public async Task<StaffUserDto> UpdateUser(Guid id, UpdateStaffUserDto request, CancellationToken ct)
    {
        var user = await _db.StaffUsers.FirstOrDefaultAsync(u => u.Id == id, ct)
                   ?? throw new NotFoundException("User not found.");
        var newPhone = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : PhoneHelper.Normalize(request.PhoneNumber);
        if (newPhone is not null && await _db.StaffUsers.AnyAsync(x => x.PhoneNumber == newPhone && x.Id != id, ct))
            throw new ConflictException("Another user already has this phone number.");
        user.FullName = request.FullName.Trim();
        user.PhoneNumber = newPhone;
        await _db.SaveChangesAsync(ct);
        return ToDto(user);
    }

    // PATCH /api/v1/admin/users/{id}/status
    public async Task SetStatus(Guid id, SetStatusDto request, CancellationToken ct)
    {
        var user = await _db.StaffUsers.FirstOrDefaultAsync(u => u.Id == id, ct)
                   ?? throw new NotFoundException("User not found.");
        if (id == _currentUser.UserIdOrNull && !request.IsActive)
            throw new BadRequestException("You cannot deactivate your own account.");

        user.IsActive = request.IsActive;
        if (!request.IsActive)
        {
            var tokens = await _db.RefreshTokens.Where(t => t.SubjectId == id && t.RevokedAt == null).ToListAsync(ct);
            foreach (var t in tokens) t.RevokedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(request.IsActive ? "users.activated" : "users.deactivated", nameof(StaffUser), id, ct: ct);
    }

    // POST /api/v1/admin/users/{id}/reset-password
    public async Task<ResetPasswordResultDto> ResetPassword(Guid id, ResetPasswordDto request, CancellationToken ct)
    {
        var user = await _db.StaffUsers.FirstOrDefaultAsync(u => u.Id == id, ct)
                   ?? throw new NotFoundException("User not found.");
        var temp = PasswordHelper.GenerateTemporary();
        user.PasswordHash = PasswordHelper.Hash(temp);
        user.MustChangePassword = request.ForceChangeOnLogin;
        user.FailedLoginCount = 0;
        user.LockoutEnd = null;
        var tokens = await _db.RefreshTokens.Where(t => t.SubjectId == id && t.RevokedAt == null).ToListAsync(ct);
        foreach (var t in tokens) t.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("users.password_reset", nameof(StaffUser), id, ct: ct);
        return new ResetPasswordResultDto { TemporaryPassword = temp };
    }

    // GET /api/v1/admin/users/{id}/roles
    public async Task<List<UserRoleDto>> GetRoles(Guid id, CancellationToken ct) =>
        await (from ur in _db.UserRoles.AsNoTracking()
               where ur.StaffUserId == id
               join r in _db.Roles on ur.RoleId equals r.Id
               select new UserRoleDto { RoleId = r.Id, RoleName = r.Name, BusinessId = ur.BusinessId, BranchId = ur.BranchId })
            .ToListAsync(ct);

    private async Task<bool> CallerIsSuperAdmin(CancellationToken ct)
    {
        var me = _currentUser.UserIdOrNull;
        if (me is null) return false;
        return await (from ur in _db.UserRoles
                      join r in _db.Roles on ur.RoleId equals r.Id
                      where ur.StaffUserId == me && r.Name == SuperAdminRole
                      select ur.Id).AnyAsync(ct);
    }

    private static StaffUserDto ToDto(StaffUser u) => new()
    {
        Id = u.Id, FullName = u.FullName, Email = u.Email, PhoneNumber = u.PhoneNumber,
        IsActive = u.IsActive, MfaEnabled = u.MfaEnabled, BusinessId = u.BusinessId, CreatedAt = u.CreatedAt
    };
}
