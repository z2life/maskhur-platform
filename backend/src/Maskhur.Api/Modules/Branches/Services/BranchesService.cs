using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Modules.Audit.Services;
using Maskhur.Api.Modules.Branches.Dtos;
using Maskhur.Api.Modules.Branches.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Branches.Services;

/// <summary>Branches of a business. Public reads show active branches only; staff see their own business.</summary>
public class BranchesService
{
    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;
    private readonly AuditService _audit;

    public BranchesService(AppDbContext db, CurrentUser currentUser, AuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    private static BranchDto ToDto(Branch b) => new()
    {
        Id = b.Id, BusinessId = b.BusinessId, Name = b.Name, Address = b.Address, City = b.City,
        Latitude = b.Latitude, Longitude = b.Longitude, Phone = b.Phone, IsActive = b.IsActive
    };

    // POST /api/v1/admin/businesses/{businessId}/branches
    public async Task<BranchDto> CreateBranch(Guid businessId, CreateBranchDto request, CancellationToken ct)
    {
        _currentUser.EnsureBusinessAccess(businessId);
        if (!await _db.Businesses.AnyAsync(b => b.Id == businessId, ct)) throw new NotFoundException("Business not found.");
        var name = request.Name.Trim();
        if (await _db.Branches.AnyAsync(b => b.BusinessId == businessId && b.Name == name, ct))
            throw new ConflictException("This business already has a branch with that name.");
        var branch = new Branch
        {
            BusinessId = businessId, Name = name, Address = request.Address.Trim(), City = request.City.Trim(),
            Latitude = request.Latitude, Longitude = request.Longitude, Phone = request.Phone?.Trim(), IsActive = true
        };
        _db.Branches.Add(branch);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("branch.create", nameof(Branch), branch.Id, null, ToDto(branch), ct);
        return ToDto(branch);
    }

    // GET /api/v1/businesses/{businessId}/branches  (public)
    public async Task<List<BranchDto>> ListBranches(Guid businessId, CancellationToken ct)
    {
        var q = _db.Branches.AsNoTracking().Where(b => b.BusinessId == businessId);
        // Business staff may also see inactive branches of their own business.
        var staffOfBusiness = _currentUser.IsStaff && (_currentUser.IsPlatformStaff || _currentUser.BusinessId == businessId);
        if (!staffOfBusiness) q = q.Where(b => b.IsActive);
        var list = await q.OrderBy(b => b.Name).ToListAsync(ct);
        return list.Select(ToDto).ToList();
    }

    // GET /api/v1/branches/{id}  (public)
    public async Task<BranchDto> GetBranch(Guid id, CancellationToken ct)
    {
        var b = await _db.Branches.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Branch not found.");
        var staffOfBusiness = _currentUser.IsStaff && (_currentUser.IsPlatformStaff || _currentUser.BusinessId == b.BusinessId);
        if (!b.IsActive && !staffOfBusiness) throw new NotFoundException("Branch not found.");
        return ToDto(b);
    }

    // PUT /api/v1/admin/branches/{id}
    public async Task<BranchDto> UpdateBranch(Guid id, UpdateBranchDto request, CancellationToken ct)
    {
        var b = await _db.Branches.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Branch not found.");
        _currentUser.EnsureBusinessAccess(b.BusinessId);
        _currentUser.EnsureBranchAccess(b.Id);
        var name = request.Name.Trim();
        if (await _db.Branches.AnyAsync(x => x.BusinessId == b.BusinessId && x.Name == name && x.Id != id, ct))
            throw new ConflictException("This business already has a branch with that name.");
        var before = ToDto(b);
        b.Name = name; b.Address = request.Address.Trim(); b.City = request.City.Trim();
        b.Latitude = request.Latitude; b.Longitude = request.Longitude; b.Phone = request.Phone?.Trim();
        b.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("branch.update", nameof(Branch), b.Id, before, ToDto(b), ct);
        return ToDto(b);
    }

    // PATCH /api/v1/admin/branches/{id}/status
    public async Task SetStatus(Guid id, SetStatusDto request, CancellationToken ct)
    {
        var b = await _db.Branches.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Branch not found.");
        _currentUser.EnsureBusinessAccess(b.BusinessId);
        _currentUser.EnsureBranchAccess(b.Id);
        var before = b.IsActive;
        b.IsActive = request.IsActive; b.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("branch.status", nameof(Branch), b.Id, new { IsActive = before }, new { request.IsActive }, ct);
    }
}
