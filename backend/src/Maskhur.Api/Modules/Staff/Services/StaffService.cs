using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Audit.Services;
using Maskhur.Api.Modules.Roles.Models;
using Maskhur.Api.Modules.Staff.Dtos;
using Maskhur.Api.Modules.Staff.Models;
using Maskhur.Api.Modules.Users.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Staff.Services;

/// <summary>A business manages its own cashiers and managers. Everything is scoped to the caller's business.</summary>
public class StaffService
{
    private static readonly string[] AllowedRoles = { "Business Manager", "Branch Manager", "Cashier" };
    private static readonly string[] BranchRoles = { "Branch Manager", "Cashier" };

    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;
    private readonly AuditService _audit;

    public StaffService(AppDbContext db, CurrentUser currentUser, AuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    private Guid MyBusiness() => _currentUser.BusinessId
        ?? throw new BadRequestException("This area is for business staff. Platform staff manage users from the admin area.");

    private async Task<StaffUser> Load(Guid id, CancellationToken ct)
    {
        var businessId = MyBusiness();
        var user = await _db.StaffUsers.FirstOrDefaultAsync(u => u.Id == id && u.BusinessId == businessId, ct)
                   ?? throw new NotFoundException("Staff member not found.");
        await EnsureVisible(user.Id, ct);
        return user;
    }

    /// <summary>A branch-restricted caller only sees staff of their own branches.</summary>
    private async Task EnsureVisible(Guid staffId, CancellationToken ct)
    {
        if (!_currentUser.IsBranchRestricted) return;
        var mine = _currentUser.BranchIds;
        var ok = await _db.StaffBranchAssignments.AnyAsync(a => a.StaffUserId == staffId && mine.Contains(a.BranchId), ct);
        if (!ok) throw new NotFoundException("Staff member not found.");
    }

    private async Task<BusinessStaffDto> ToDtoAsync(StaffUser u, CancellationToken ct)
    {
        var branches = await _db.StaffBranchAssignments.AsNoTracking().Where(a => a.StaffUserId == u.Id).Select(a => a.BranchId).ToListAsync(ct);
        var role = await (from ur in _db.UserRoles.AsNoTracking() join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
                          where ur.StaffUserId == u.Id select r.Name).FirstOrDefaultAsync(ct);
        return new BusinessStaffDto
        {
            Id = u.Id, FullName = u.FullName, Email = u.Email, PhoneNumber = u.PhoneNumber, IsActive = u.IsActive,
            BranchIds = branches, RoleName = role
        };
    }

    private async Task CheckBranches(Guid businessId, List<Guid> branchIds, CancellationToken ct)
    {
        if (branchIds.Count == 0) return;
        var ids = branchIds.Distinct().ToList();
        var count = await _db.Branches.CountAsync(b => b.BusinessId == businessId && ids.Contains(b.Id), ct);
        if (count != ids.Count) throw new BadRequestException("One or more branches do not belong to your business.");
        // A branch manager can only hand out their own branches.
        if (_currentUser.IsBranchRestricted && ids.Any(b => !_currentUser.BranchIds.Contains(b)))
            throw new ForbiddenException("You can only assign your own branches.");
    }

    // POST /api/v1/business/staff
    public async Task<BusinessStaffDto> CreateStaff(CreateBusinessStaffDto request, CancellationToken ct)
    {
        var businessId = MyBusiness();
        var roleName = request.Role.Trim();
        var allowed = AllowedRoles.FirstOrDefault(r => r.Equals(roleName, StringComparison.OrdinalIgnoreCase))
                      ?? throw new BadRequestException("Role must be Business Manager, Branch Manager or Cashier.");
        if (allowed == "Business Manager" && _currentUser.IsBranchRestricted)
            throw new ForbiddenException("Only a business manager can create another business manager.");
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == allowed, ct) ?? throw new BadRequestException("Role is not set up yet. Ask the platform admin to run the seed.");

        var email = request.Email.Trim().ToLowerInvariant();
        if (!System.Net.Mail.MailAddress.TryCreate(email, out _)) throw new BadRequestException("Invalid email address.");
        if (await _db.StaffUsers.AnyAsync(u => u.Email == email, ct)) throw new ConflictException("A user with this email already exists.");

        var newPhone = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : PhoneHelper.Normalize(request.PhoneNumber);
        if (newPhone is not null && await _db.StaffUsers.AnyAsync(u => u.PhoneNumber == newPhone, ct))
            throw new ConflictException("Another user already has this phone number.");

        var branchIds = request.BranchIds.Distinct().ToList();
        if (BranchRoles.Contains(allowed) && branchIds.Count == 0) throw new BadRequestException("Choose at least one branch for this role.");
        await CheckBranches(businessId, branchIds, ct);

        var temp = PasswordHelper.GenerateTemporary();
        var user = new StaffUser
        {
            FullName = request.FullName.Trim(), Email = email,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : PhoneHelper.Normalize(request.PhoneNumber),
            PasswordHash = PasswordHelper.Hash(temp), IsActive = true, MustChangePassword = true, BusinessId = businessId
        };
        _db.StaffUsers.Add(user);
        _db.UserRoles.Add(new UserRole { StaffUserId = user.Id, RoleId = role.Id, BusinessId = businessId });
        foreach (var b in branchIds) _db.StaffBranchAssignments.Add(new StaffBranchAssignment { StaffUserId = user.Id, BranchId = b });
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("staff.create", nameof(StaffUser), user.Id, null, new { user.Email, Role = allowed, businessId, branchIds }, ct);

        var dto = await ToDtoAsync(user, ct);
        dto.TemporaryPassword = temp;
        return dto;
    }

    // GET /api/v1/business/staff
    public async Task<PagedResult<BusinessStaffDto>> ListStaff(PagedQuery query, CancellationToken ct)
    {
        var businessId = MyBusiness();
        var q = _db.StaffUsers.AsNoTracking().Where(u => u.BusinessId == businessId);
        if (_currentUser.IsBranchRestricted)
        {
            var mine = _currentUser.BranchIds;
            q = q.Where(u => _db.StaffBranchAssignments.Any(a => a.StaffUserId == u.Id && mine.Contains(a.BranchId)));
        }
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(u => u.FullName.Contains(s) || u.Email.Contains(s));
        }
        var page = await q.OrderBy(u => u.FullName).ToPagedAsync(query, ct);
        var ids = page.Items.Select(u => u.Id).ToList();
        var assigns = await _db.StaffBranchAssignments.AsNoTracking().Where(a => ids.Contains(a.StaffUserId)).ToListAsync(ct);
        var roles = await (from ur in _db.UserRoles.AsNoTracking() join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
                           where ids.Contains(ur.StaffUserId) select new { ur.StaffUserId, r.Name }).ToListAsync(ct);
        return new PagedResult<BusinessStaffDto>
        {
            Page = page.Page, PageSize = page.PageSize, TotalCount = page.TotalCount,
            Items = page.Items.Select(u => new BusinessStaffDto
            {
                Id = u.Id, FullName = u.FullName, Email = u.Email, PhoneNumber = u.PhoneNumber, IsActive = u.IsActive,
                BranchIds = assigns.Where(a => a.StaffUserId == u.Id).Select(a => a.BranchId).ToList(),
                RoleName = roles.FirstOrDefault(r => r.StaffUserId == u.Id)?.Name
            }).ToList()
        };
    }

    // GET /api/v1/business/staff/{id}
    public async Task<BusinessStaffDto> GetStaff(Guid id, CancellationToken ct) => await ToDtoAsync(await Load(id, ct), ct);

    // PUT /api/v1/business/staff/{id}
    public async Task<BusinessStaffDto> UpdateStaff(Guid id, UpdateBusinessStaffDto request, CancellationToken ct)
    {
        var u = await Load(id, ct);
        var before = new { u.FullName, u.PhoneNumber };
        var newPhone = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : PhoneHelper.Normalize(request.PhoneNumber);
        if (newPhone is not null && await _db.StaffUsers.AnyAsync(x => x.PhoneNumber == newPhone && x.Id != u.Id, ct))
            throw new ConflictException("Another user already has this phone number.");
        u.FullName = request.FullName.Trim();
        u.PhoneNumber = newPhone;
        u.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("staff.update", nameof(StaffUser), u.Id, before, new { u.FullName, u.PhoneNumber }, ct);
        return await ToDtoAsync(u, ct);
    }

    // POST /api/v1/business/staff/{id}/branches  (replaces the list)
    public async Task AssignBranches(Guid id, AssignBranchesDto request, CancellationToken ct)
    {
        var u = await Load(id, ct);
        var ids = request.BranchIds.Distinct().ToList();
        await CheckBranches(MyBusiness(), ids, ct);
        var roleName = await (from ur in _db.UserRoles join r in _db.Roles on ur.RoleId equals r.Id where ur.StaffUserId == u.Id select r.Name).FirstOrDefaultAsync(ct);
        if (roleName is not null && BranchRoles.Contains(roleName) && ids.Count == 0) throw new BadRequestException("This role needs at least one branch.");
        var existing = await _db.StaffBranchAssignments.Where(a => a.StaffUserId == u.Id).ToListAsync(ct);
        // A restricted caller only changes the branches they themselves hold.
        var removable = _currentUser.IsBranchRestricted ? existing.Where(a => _currentUser.BranchIds.Contains(a.BranchId)).ToList() : existing;
        _db.StaffBranchAssignments.RemoveRange(removable.Where(a => !ids.Contains(a.BranchId)));
        foreach (var b in ids.Where(b => existing.All(a => a.BranchId != b)))
            _db.StaffBranchAssignments.Add(new StaffBranchAssignment { StaffUserId = u.Id, BranchId = b });
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("staff.branches", nameof(StaffUser), u.Id, new { Before = existing.Select(a => a.BranchId) }, new { After = ids }, ct);
    }

    // PATCH /api/v1/business/staff/{id}/status
    public async Task SetStatus(Guid id, SetStatusDto request, CancellationToken ct)
    {
        var u = await Load(id, ct);
        if (u.Id == _currentUser.UserIdOrNull && !request.IsActive) throw new BadRequestException("You cannot deactivate your own account.");
        var before = u.IsActive;
        u.IsActive = request.IsActive; u.UpdatedAt = DateTime.UtcNow;
        if (!request.IsActive)
        {
            // Deactivated staff are signed out everywhere.
            var tokens = await _db.RefreshTokens.Where(t => t.SubjectId == u.Id && t.RevokedAt == null).ToListAsync(ct);
            foreach (var t in tokens) t.RevokedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("staff.status", nameof(StaffUser), u.Id, new { IsActive = before }, new { request.IsActive }, ct);
    }
}
