using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Audit.Services;
using Maskhur.Api.Modules.Roles.Models;
using Microsoft.EntityFrameworkCore;
using Maskhur.Api.Modules.Roles.Dtos;

namespace Maskhur.Api.Modules.Roles.Services;

/// <summary>Business logic for Roles (Step 3). Concrete class, no interface.</summary>
public class RolesService
{
    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;

    private readonly AuditService _audit;

    public RolesService(AppDbContext db, CurrentUser currentUser, AuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    private async Task<Role> LoadRole(Guid id, CancellationToken ct) =>
        await _db.Roles.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundException("Role not found.");

    private static RoleDto ToDto(Role r) => new() { Id = r.Id, Name = r.Name, Description = r.Description, IsSystem = r.IsSystem };

    // POST /api/v1/admin/roles
    public async Task<RoleDto> CreateRole(CreateRoleDto request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (await _db.Roles.AnyAsync(r => r.Name == name, ct)) throw new ConflictException("A role with this name already exists.");
        var role = new Role { Name = name, Description = request.Description?.Trim(), IsSystem = false };
        _db.Roles.Add(role);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("role.create", nameof(Role), role.Id, null, ToDto(role), ct);
        return ToDto(role);
    }

    // GET /api/v1/admin/roles
    public Task<PagedResult<RoleDto>> ListRoles(PagedQuery query, CancellationToken ct) =>
        _db.Roles.AsNoTracking().OrderBy(r => r.Name)
            .Select(r => new RoleDto { Id = r.Id, Name = r.Name, Description = r.Description, IsSystem = r.IsSystem })
            .ToPagedAsync(query, ct);

    // PUT /api/v1/admin/roles/{id}
    public async Task<RoleDto> UpdateRole(Guid id, UpdateRoleDto request, CancellationToken ct)
    {
        var role = await LoadRole(id, ct);
        var name = request.Name.Trim();
        if (role.IsSystem && !string.Equals(role.Name, name, StringComparison.Ordinal))
            throw new BadRequestException("System roles cannot be renamed.");
        if (await _db.Roles.AnyAsync(r => r.Name == name && r.Id != id, ct)) throw new ConflictException("A role with this name already exists.");
        var before = ToDto(role);
        role.Name = name; role.Description = request.Description?.Trim(); role.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("role.update", nameof(Role), role.Id, before, ToDto(role), ct);
        return ToDto(role);
    }

    // DELETE /api/v1/admin/roles/{id}
    public async Task DeleteRole(Guid id, CancellationToken ct)
    {
        var role = await LoadRole(id, ct);
        if (role.IsSystem) throw new BadRequestException("System roles cannot be deleted.");
        if (await _db.UserRoles.AnyAsync(u => u.RoleId == id, ct)) throw new ConflictException("This role is still assigned to users. Remove it from them first.");
        _db.RolePermissions.RemoveRange(_db.RolePermissions.Where(rp => rp.RoleId == id));
        _db.Roles.Remove(role);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("role.delete", nameof(Role), id, ToDto(role), null, ct);
    }

    // GET /api/v1/admin/permissions
    public Task<List<PermissionDto>> ListPermissions(CancellationToken ct) =>
        _db.Permissions.AsNoTracking().OrderBy(p => p.Code)
            .Select(p => new PermissionDto { Id = p.Id, Code = p.Code, Description = p.Description }).ToListAsync(ct);

    // POST /api/v1/admin/roles/{id}/permissions
    public async Task AssignPermissions(Guid id, AssignPermissionsDto request, CancellationToken ct)
    {
        var role = await LoadRole(id, ct);
        var ids = request.PermissionIds.Distinct().ToList();
        var perms = await _db.Permissions.Where(p => ids.Contains(p.Id)).ToListAsync(ct);
        if (perms.Count != ids.Count) throw new BadRequestException("One or more permissions do not exist.");
        // Rule management and integrations are Super Admin only: no other role may hold them.
        if (role.Name != "Super Admin" && perms.Any(p => Permissions.SuperAdminOnly.Contains(p.Code)))
            throw new BadRequestException("Loyalty rule and integration permissions belong to the Super Admin only.");
        if (role.Name == "Super Admin") throw new BadRequestException("The Super Admin role always holds every permission.");
        var existing = await _db.RolePermissions.Where(rp => rp.RoleId == id).ToListAsync(ct);
        var before = await _db.Permissions.Where(p => existing.Select(e => e.PermissionId).Contains(p.Id)).Select(p => p.Code).ToListAsync(ct);
        _db.RolePermissions.RemoveRange(existing.Where(e => !ids.Contains(e.PermissionId)));
        foreach (var pid in ids.Where(pid => existing.All(e => e.PermissionId != pid)))
            _db.RolePermissions.Add(new RolePermission { RoleId = id, PermissionId = pid });
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("role.permissions", nameof(Role), id, new { Permissions = before }, new { Permissions = perms.Select(p => p.Code) }, ct);
    }

    // GET /api/v1/admin/roles/{id}/permissions
    public async Task<List<PermissionDto>> GetRolePermissions(Guid id, CancellationToken ct)
    {
        await LoadRole(id, ct);
        return await (from rp in _db.RolePermissions.AsNoTracking() join p in _db.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
                      where rp.RoleId == id orderby p.Code
                      select new PermissionDto { Id = p.Id, Code = p.Code, Description = p.Description }).ToListAsync(ct);
    }

    // POST /api/v1/admin/users/{id}/roles
    public async Task AssignRoleToUser(Guid id, AssignUserRoleDto request, CancellationToken ct)
    {
        if (!await _db.StaffUsers.AnyAsync(u => u.Id == id, ct)) throw new NotFoundException("User not found.");
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Id == request.RoleId, ct)
                   ?? throw new BadRequestException("Role not found.");
        if (role.Name == "Super Admin")
        {
            var me = _currentUser.UserIdOrNull;
            var callerIsSuper = await (from ur in _db.UserRoles
                                       join r in _db.Roles on ur.RoleId equals r.Id
                                       where ur.StaffUserId == me && r.Name == "Super Admin"
                                       select ur.Id).AnyAsync(ct);
            if (!callerIsSuper) throw new ForbiddenException("Only a Super Admin can grant the Super Admin role.");
        }
        if (await _db.UserRoles.AnyAsync(x => x.StaffUserId == id && x.RoleId == request.RoleId &&
                                              x.BusinessId == request.BusinessId && x.BranchId == request.BranchId, ct))
            return;
        _db.UserRoles.Add(new UserRole { StaffUserId = id, RoleId = request.RoleId, BusinessId = request.BusinessId, BranchId = request.BranchId });
        await _db.SaveChangesAsync(ct);
    }

    // DELETE /api/v1/admin/users/{id}/roles/{roleId}
    public async Task RemoveRoleFromUser(Guid id, Guid roleId, CancellationToken ct)
    {
        var rows = await _db.UserRoles.Where(x => x.StaffUserId == id && x.RoleId == roleId).ToListAsync(ct);
        if (rows.Count == 0) throw new NotFoundException("Role assignment not found.");
        var role = await _db.Roles.FirstAsync(r => r.Id == roleId, ct);
        if (role.Name == "Super Admin")
        {
            var others = await (from ur in _db.UserRoles
                                where ur.RoleId == roleId && ur.StaffUserId != id
                                select ur.Id).AnyAsync(ct);
            if (!others) throw new BadRequestException("Cannot remove the last Super Admin.");
        }
        _db.UserRoles.RemoveRange(rows);
        await _db.SaveChangesAsync(ct);
    }
}
