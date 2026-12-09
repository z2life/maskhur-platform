using Maskhur.Api.Modules.Uploads.Services;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Audit.Services;
using Maskhur.Api.Modules.Offers.Dtos;
using Maskhur.Api.Modules.Offers.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Offers.Services;

/// <summary>
/// Offers: a business drafts and submits, a platform reviewer approves or rejects.
/// Members only ever see approved offers that are running now.
/// </summary>
public class OffersService
{
    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;
    private readonly AuditService _audit;

    public OffersService(AppDbContext db, CurrentUser currentUser, AuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    private static OfferDto ToDto(Offer o) => new()
    {
        Id = o.Id, BusinessId = o.BusinessId, Title = o.Title, Description = o.Description, ImageUrl = o.ImageUrl,
        StartsAt = o.StartsAt, EndsAt = o.EndsAt, Status = o.Status, Terms = o.Terms
    };

    private static void Validate(OfferRequestDto r)
    {
        r.StartsAt = DateHelper.AsUtc(r.StartsAt);
        r.EndsAt = DateHelper.AsUtcEndOfDay(r.EndsAt);
        CheckImage(r.ImageUrl);
        if (r.EndsAt <= r.StartsAt) throw new BadRequestException("The end date must be after the start date.");
        if (r.EndsAt <= DateTime.UtcNow) throw new BadRequestException("The end date is already in the past.");
    }

    private async Task<Offer> Load(Guid id, CancellationToken ct) =>
        await _db.Offers.FirstOrDefaultAsync(o => o.Id == id, ct) ?? throw new NotFoundException("Offer not found.");

    // POST /api/v1/admin/offers
    public async Task<OfferDto> CreateOffer(OfferRequestDto request, CancellationToken ct)
    {
        // Business staff always create for their own business.
        var businessId = _currentUser.BusinessId ?? request.BusinessId;
        _currentUser.EnsureBusinessAccess(businessId);
        if (!await _db.Businesses.AnyAsync(b => b.Id == businessId, ct)) throw new BadRequestException("Business not found.");
        Validate(request);
        var title = request.Title.Trim();
        if (await _db.Offers.AnyAsync(x => x.BusinessId == businessId && x.Title == title && x.Status != OfferStatus.Rejected, ct))
            throw new ConflictException("This business already has an offer with this title.");
        var o = new Offer
        {
            BusinessId = businessId, Title = request.Title.Trim(), Description = request.Description?.Trim(), ImageUrl = PublicUrl.ToStored(request.ImageUrl?.Trim()),
            StartsAt = request.StartsAt, EndsAt = request.EndsAt, Terms = request.Terms?.Trim(),
            Status = OfferStatus.Draft, SubmittedBy = null
        };
        _db.Offers.Add(o);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("offer.create", nameof(Offer), o.Id, null, ToDto(o), ct);
        return ToDto(o);
    }

    // GET /api/v1/offers  (public: approved and running now)
    public Task<PagedResult<OfferDto>> ListActiveOffers(PagedQuery query, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var q = _db.Offers.AsNoTracking().Where(o => o.Status == OfferStatus.Approved && o.StartsAt <= now && o.EndsAt >= now);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(o => o.Title.Contains(s));
        }
        return q.OrderBy(o => o.EndsAt).Select(o => new OfferDto
        {
            Id = o.Id, BusinessId = o.BusinessId, Title = o.Title, Description = o.Description, ImageUrl = o.ImageUrl,
            StartsAt = o.StartsAt, EndsAt = o.EndsAt, Status = o.Status, Terms = o.Terms
        }).ToPagedAsync(query, ct);
    }

    // GET /api/v1/offers/{id}  (public for running offers; staff of the business can also open drafts)
    public async Task<OfferDto> GetOffer(Guid id, CancellationToken ct)
    {
        var o = await _db.Offers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Offer not found.");
        var now = DateTime.UtcNow;
        var running = o.Status == OfferStatus.Approved && o.StartsAt <= now && o.EndsAt >= now;
        var staff = _currentUser.IsStaff && (_currentUser.IsPlatformStaff || _currentUser.BusinessId == o.BusinessId);
        if (!running && !staff) throw new NotFoundException("Offer not found.");
        return ToDto(o);
    }

    // PUT /api/v1/admin/offers/{id}  (only while Draft or Rejected; editing returns it to Draft)
    public async Task<OfferDto> UpdateOffer(Guid id, OfferRequestDto request, CancellationToken ct)
    {
        var o = await Load(id, ct);
        _currentUser.EnsureBusinessAccess(o.BusinessId);
        if (o.Status is not (OfferStatus.Draft or OfferStatus.Rejected))
            throw new ConflictException("Only a draft or rejected offer can be edited.");
        Validate(request);
        var newTitle = request.Title.Trim();
        if (await _db.Offers.AnyAsync(x => x.BusinessId == o.BusinessId && x.Title == newTitle && x.Id != o.Id && x.Status != OfferStatus.Rejected, ct))
            throw new ConflictException("This business already has an offer with this title.");
        var before = ToDto(o);
        o.Title = request.Title.Trim(); o.Description = request.Description?.Trim(); o.ImageUrl = PublicUrl.ToStored(request.ImageUrl?.Trim());
        o.StartsAt = request.StartsAt; o.EndsAt = request.EndsAt; o.Terms = request.Terms?.Trim();
        o.Status = OfferStatus.Draft; o.ReviewComment = null; o.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("offer.update", nameof(Offer), o.Id, before, ToDto(o), ct);
        return ToDto(o);
    }

    // POST /api/v1/admin/offers/{id}/submit
    public async Task<OfferDto> SubmitOffer(Guid id, CancellationToken ct)
    {
        var o = await Load(id, ct);
        _currentUser.EnsureBusinessAccess(o.BusinessId);
        if (o.Status != OfferStatus.Draft) throw new ConflictException("Only a draft can be submitted for approval.");
        if (o.EndsAt <= DateTime.UtcNow) throw new BadRequestException("The end date is already in the past.");
        o.Status = OfferStatus.PendingApproval; o.SubmittedBy = _currentUser.UserIdOrNull; o.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("offer.submit", nameof(Offer), o.Id, new { Status = OfferStatus.Draft }, new { o.Status }, ct);
        return ToDto(o);
    }

    // POST /api/v1/admin/offers/{id}/approve
    public async Task<OfferDto> ApproveOffer(Guid id, ReviewOfferDto request, CancellationToken ct)
    {
        var o = await Load(id, ct);
        if (o.Status != OfferStatus.PendingApproval) throw new ConflictException("Only an offer waiting for approval can be approved.");
        o.Status = OfferStatus.Approved; o.ReviewedBy = _currentUser.UserIdOrNull; o.ReviewComment = request.Comment?.Trim(); o.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("offer.approve", nameof(Offer), o.Id, new { Status = OfferStatus.PendingApproval }, new { o.Status, o.ReviewComment }, ct);
        return ToDto(o);
    }

    // POST /api/v1/admin/offers/{id}/reject
    public async Task<OfferDto> RejectOffer(Guid id, ReviewOfferDto request, CancellationToken ct)
    {
        var o = await Load(id, ct);
        if (o.Status != OfferStatus.PendingApproval) throw new ConflictException("Only an offer waiting for approval can be rejected.");
        if (string.IsNullOrWhiteSpace(request.Comment)) throw new BadRequestException("Please give a reason so the business can fix the offer.");
        o.Status = OfferStatus.Rejected; o.ReviewedBy = _currentUser.UserIdOrNull; o.ReviewComment = request.Comment.Trim(); o.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("offer.reject", nameof(Offer), o.Id, new { Status = OfferStatus.PendingApproval }, new { o.Status, o.ReviewComment }, ct);
        return ToDto(o);
    }

    private static BannerDto ToDto(Banner b) => new() { Id = b.Id, Title = b.Title, ImageUrl = b.ImageUrl, LinkUrl = b.LinkUrl, SortOrder = b.SortOrder, IsActive = b.IsActive };

    // GET /api/v1/admin/banners
    public async Task<List<BannerDto>> ListBanners(CancellationToken ct) =>
        (await _db.Banners.AsNoTracking().OrderBy(b => b.SortOrder).ThenBy(b => b.CreatedAt).ToListAsync(ct)).Select(ToDto).ToList();

    // GET /api/v1/banners  (public, active only)
    public async Task<List<BannerDto>> ListActiveBanners(CancellationToken ct) =>
        (await _db.Banners.AsNoTracking().Where(b => b.IsActive).OrderBy(b => b.SortOrder).ToListAsync(ct)).Select(ToDto).ToList();

    private static void CheckImage(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        var u = url.Trim();
        if (u.Contains("google.", StringComparison.OrdinalIgnoreCase) && (u.Contains("/imgres", StringComparison.OrdinalIgnoreCase) || u.Contains("/search?", StringComparison.OrdinalIgnoreCase)))
            throw new BadRequestException("That is a Google Images page link, not the picture itself. Open the image, right-click it, choose 'Copy image address', and paste that link (it usually ends in .jpg, .png or .webp).");
        if (!u.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !u.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && !u.StartsWith("/"))
            throw new BadRequestException("The image link must start with https://");
    }

    // POST /api/v1/admin/banners
    public async Task<BannerDto> CreateBanner(BannerRequestDto request, CancellationToken ct)
    {
        CheckImage(request.ImageUrl);
        var bt = request.Title.Trim();
        if (await _db.Banners.AnyAsync(x => x.Title == bt, ct)) throw new ConflictException("A banner with this title already exists.");
        var b = new Banner { Title = request.Title.Trim(), ImageUrl = PublicUrl.ToStored(request.ImageUrl.Trim())!, LinkUrl = request.LinkUrl?.Trim(), SortOrder = request.SortOrder, IsActive = request.IsActive };
        _db.Banners.Add(b);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("banner.create", nameof(Banner), b.Id, null, ToDto(b), ct);
        return ToDto(b);
    }

    // PUT /api/v1/admin/banners/{id}
    public async Task<BannerDto> UpdateBanner(Guid id, BannerRequestDto request, CancellationToken ct)
    {
        var b = await _db.Banners.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Banner not found.");
        CheckImage(request.ImageUrl);
        var bt = request.Title.Trim();
        if (await _db.Banners.AnyAsync(x => x.Title == bt && x.Id != id, ct)) throw new ConflictException("A banner with this title already exists.");
        var before = ToDto(b);
        b.Title = request.Title.Trim(); b.ImageUrl = PublicUrl.ToStored(request.ImageUrl.Trim())!; b.LinkUrl = request.LinkUrl?.Trim(); b.SortOrder = request.SortOrder; b.IsActive = request.IsActive; b.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("banner.update", nameof(Banner), b.Id, before, ToDto(b), ct);
        return ToDto(b);
    }

    // GET /api/v1/admin/offers  (review queue and the business's own offers)
    public Task<PagedResult<OfferDto>> ListAdminOffers(PagedQuery query, OfferStatus? status, CancellationToken ct)
    {
        var q = _db.Offers.AsNoTracking().AsQueryable();
        if (_currentUser.BusinessId.HasValue) { var b = _currentUser.BusinessId.Value; q = q.Where(o => o.BusinessId == b); }
        if (status.HasValue) q = q.Where(o => o.Status == status);
        if (!string.IsNullOrWhiteSpace(query.Search)) { var s = query.Search.Trim(); q = q.Where(o => o.Title.Contains(s)); }
        return q.OrderByDescending(o => o.CreatedAt).Select(o => new OfferDto
        {
            Id = o.Id, BusinessId = o.BusinessId, Title = o.Title, Description = o.Description, ImageUrl = o.ImageUrl,
            StartsAt = o.StartsAt, EndsAt = o.EndsAt, Status = o.Status, Terms = o.Terms
        }).ToPagedAsync(query, ct);
    }
}
