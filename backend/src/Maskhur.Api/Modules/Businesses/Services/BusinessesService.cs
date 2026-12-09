using Maskhur.Api.Modules.Uploads.Services;
using System.Linq.Expressions;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Audit.Services;
using Maskhur.Api.Modules.Businesses.Dtos;
using Maskhur.Api.Modules.Businesses.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Businesses.Services;

/// <summary>Reference implementation of the service pattern (Step 5).</summary>
public class BusinessesService
{
    private readonly AppDbContext _db;
    private readonly AuditService _audit;
    private readonly CurrentUser _user;

    public BusinessesService(AppDbContext db, AuditService audit, CurrentUser user)
    {
        _db = db;
        _audit = audit;
        _user = user;
    }

    private static readonly Expression<Func<Business, BusinessDto>> ToDto = b => new BusinessDto
    {
        Id = b.Id, NameEn = b.NameEn, NameAr = b.NameAr, Category = b.Category, Description = b.Description,
        LogoUrl = b.LogoUrl, ContactPhone = b.ContactPhone, ContactEmail = b.ContactEmail,
        IsActive = b.IsActive, CreatedAt = b.CreatedAt
    };

    private static readonly Expression<Func<Business, PublicBusinessDto>> ToPublicDto = b => new PublicBusinessDto
    {
        Id = b.Id, NameEn = b.NameEn, NameAr = b.NameAr, Category = b.Category,
        Description = b.Description, LogoUrl = b.LogoUrl
    };

    /// <summary>Another business must not have the same name (English or Arabic), contact email or contact phone.</summary>
    private async Task CheckDuplicates(string? nameEn, string? nameAr, string? email, string? phone, Guid? selfId, CancellationToken ct)
    {
        var en = nameEn?.Trim(); var ar = nameAr?.Trim(); var em = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        var ph = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        if (!string.IsNullOrEmpty(en) && await _db.Businesses.AnyAsync(b => b.NameEn == en && b.Id != selfId, ct))
            throw new ConflictException("A business with this English name already exists.");
        if (!string.IsNullOrEmpty(ar) && await _db.Businesses.AnyAsync(b => b.NameAr == ar && b.Id != selfId, ct))
            throw new ConflictException("A business with this Arabic name already exists.");
        if (em is not null && await _db.Businesses.AnyAsync(b => b.ContactEmail == em && b.Id != selfId, ct))
            throw new ConflictException("Another business already uses this contact email.");
        if (ph is not null && await _db.Businesses.AnyAsync(b => b.ContactPhone == ph && b.Id != selfId, ct))
            throw new ConflictException("Another business already uses this contact phone number.");
    }

    public async Task<BusinessDto> CreateBusiness(CreateBusinessDto request, CancellationToken ct)
    {
        await CheckDuplicates(request.NameEn, request.NameAr, request.ContactEmail, request.ContactPhone, null, ct);

        var entity = new Business
        {
            NameEn = request.NameEn, NameAr = request.NameAr, Category = request.Category,
            Description = request.Description, LogoUrl = PublicUrl.ToStored(request.LogoUrl),
            ContactPhone = request.ContactPhone, ContactEmail = request.ContactEmail, IsActive = true
        };
        _db.Businesses.Add(entity);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("business.created", nameof(Business), entity.Id, null, request, ct);
        return ToDto.Compile()(entity);
    }

    public Task<PagedResult<BusinessDto>> ListBusinesses(PagedQuery query, CancellationToken ct)
    {
        var q = _db.Businesses.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Search))
            q = q.Where(b => b.NameEn.Contains(query.Search) || b.NameAr.Contains(query.Search));
        return q.OrderBy(b => b.NameEn).Select(ToDto).ToPagedAsync(query, ct);
    }

    public async Task<BusinessDto> GetBusiness(Guid id, CancellationToken ct)
    {
        _user.EnsureBusinessAccess(id);
        return await _db.Businesses.AsNoTracking().Where(b => b.Id == id).Select(ToDto).FirstOrDefaultAsync(ct)
               ?? throw new NotFoundException("Business not found.");
    }

    public async Task<BusinessDto> UpdateBusiness(Guid id, UpdateBusinessDto request, CancellationToken ct)
    {
        var entity = await _db.Businesses.FirstOrDefaultAsync(b => b.Id == id, ct)
                     ?? throw new NotFoundException("Business not found.");
        var before = ToDto.Compile()(entity);
        await CheckDuplicates(request.NameEn, request.NameAr, request.ContactEmail, request.ContactPhone, id, ct);

        entity.NameEn = request.NameEn; entity.NameAr = request.NameAr; entity.Category = request.Category;
        entity.Description = request.Description; entity.LogoUrl = PublicUrl.ToStored(request.LogoUrl);
        entity.ContactPhone = request.ContactPhone; entity.ContactEmail = request.ContactEmail;
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync("business.updated", nameof(Business), id, before, request, ct);
        return ToDto.Compile()(entity);
    }

    public async Task SetStatus(Guid id, SetStatusDto request, CancellationToken ct)
    {
        var entity = await _db.Businesses.FirstOrDefaultAsync(b => b.Id == id, ct)
                     ?? throw new NotFoundException("Business not found.");
        var before = entity.IsActive;
        entity.IsActive = request.IsActive;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("business.status_changed", nameof(Business), id, new { IsActive = before }, new { request.IsActive }, ct);
    }

    public Task<PagedResult<PublicBusinessDto>> ListPublic(PagedQuery query, CancellationToken ct)
    {
        var q = _db.Businesses.AsNoTracking().Where(b => b.IsActive);
        if (!string.IsNullOrWhiteSpace(query.Search))
            q = q.Where(b => b.NameEn.Contains(query.Search) || b.NameAr.Contains(query.Search) || b.Category.Contains(query.Search));
        return q.OrderBy(b => b.NameEn).Select(ToPublicDto).ToPagedAsync(query, ct);
    }

    public async Task<PublicBusinessDto> GetPublic(Guid id, CancellationToken ct) =>
        await _db.Businesses.AsNoTracking().Where(b => b.Id == id && b.IsActive).Select(ToPublicDto).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("Business not found.");
}
