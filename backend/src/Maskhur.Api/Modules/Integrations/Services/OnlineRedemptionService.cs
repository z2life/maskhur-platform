using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Integrations.Models;
using Maskhur.Api.Modules.Integrations.Services;
using Maskhur.Api.Modules.Redemptions.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Redemptions.Services;

/// <summary>
/// Spending points on an ONLINE order. The member picks the shop in the app, the points are held, and a one-time
/// Shopify discount code is created. When Shopify tells us the order was paid with that code, the points are spent.
/// It reuses the normal hold / confirm code, so the rules are the same as at the counter.
/// </summary>
public class OnlineRedemptionService
{
    /// <summary>The code works for 30 minutes; the hold lasts longer so a late "order paid" message can still spend the points.</summary>
    public const int CodeMinutes = 30;
    public const int HoldMinutes = 60;

    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;
    private readonly RedemptionsService _redemptions;
    private readonly SecretProtector _secrets;
    private readonly ShopifyClient _shopify;

    public OnlineRedemptionService(AppDbContext db, CurrentUser currentUser, RedemptionsService redemptions, SecretProtector secrets, ShopifyClient shopify)
    {
        _db = db; _currentUser = currentUser; _redemptions = redemptions; _secrets = secrets; _shopify = shopify;
    }

    // GET /api/v1/me/online-shops
    public async Task<List<OnlineShopDto>> ListShops(CancellationToken ct)
    {
        var shops = await (from i in _db.PosIntegrations.AsNoTracking()
                           join b in _db.Businesses.AsNoTracking() on i.BusinessId equals b.Id
                           where i.Provider == PosProvider.Shopify && i.IsActive && b.IsActive
                                 && i.CredentialProtected != null && i.WebhookSecretProtected != null
                           orderby b.NameEn
                           select new OnlineShopDto
                           {
                               IntegrationId = i.Id, BusinessId = b.Id, BusinessNameEn = b.NameEn, BusinessNameAr = b.NameAr,
                               LogoUrl = b.LogoUrl, ShopUrl = "https://" + i.BaseUrl
                           }).ToListAsync(ct);
        return shops;
    }

    // POST /api/v1/me/redemptions/online
    public async Task<RedemptionDto> Create(OnlineRedeemRequestDto request, string idempotencyKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("The Idempotency-Key header is required.");
        var memberId = _currentUser.UserId;

        var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.IntegrationId && x.Provider == PosProvider.Shopify && x.IsActive, ct)
                ?? throw new NotFoundException("This online shop is not available.");
        var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("This shop is not ready for online redemption yet.");

        var now = DateTime.UtcNow;
        // One open online code at a time per shop, so points cannot be locked in several codes by mistake.
        var open = await _db.Redemptions.AsNoTracking().FirstOrDefaultAsync(r => r.MemberId == memberId && r.PosIntegrationId == i.Id
            && r.Status == RedemptionStatus.Hold && r.DiscountCode != null && r.HoldExpiresAt > now, ct);
        if (open is not null)
        {
            // Same request sent again (same key): hand back the code already created.
            if (open.IdempotencyKey == idempotencyKey.Trim()) return await _redemptions.GetCore(open.Id, i.BusinessId, ct);
            throw new ConflictException("You already have an open discount code for this shop. Use it, or wait for it to expire.");
        }

        var branchId = await ResolveBranch(i, ct);
        var created = await _redemptions.CreateHoldCore(i.BusinessId, branchId, null, i.Id,
            new CreateRedemptionDto { BranchId = branchId, MemberId = memberId, Points = request.Points, BillAmount = request.BillAmount },
            idempotencyKey, ct);
        if (created.DiscountCode is not null) return created;   // a retry of a request that already finished
        if (created.Status != RedemptionStatus.Hold) throw new ConflictException("This request was already closed. Start a new one.");

        // The member asked for this themselves, so no second approval is needed, and the hold lasts longer than the code.
        var code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
        var r = await _db.Redemptions.FirstAsync(x => x.Id == created.Id, ct);
        r.DiscountCode = code;
        r.MemberConfirmedAt = now;
        r.HoldExpiresAt = now.AddMinutes(HoldMinutes);
        await _db.SaveChangesAsync(ct);

        try
        {
            await _shopify.CreateDiscountCode(i.BaseUrl, token, code, r.DiscountAmount, now.AddMinutes(CodeMinutes), ct);
        }
        catch
        {
            // No code could be made, so give the points back at once.
            r.DiscountCode = null;
            await _db.SaveChangesAsync(ct);
            await _redemptions.CancelCore(r.Id, i.BusinessId, ct);
            throw;
        }
        return await _redemptions.GetCore(r.Id, i.BusinessId, ct);
    }

    /// <summary>
    /// Called when a Shopify order is paid. If one of its discount codes is a Maskhur code that is still held, the points are spent.
    /// Never throws: a problem here must not stop the points from being earned for the order.
    /// </summary>
    public async Task<string?> ConfirmByOrderCodes(PosIntegration i, IEnumerable<string> codes, CancellationToken ct)
    {
        try
        {
            var list = codes.Select(c => (c ?? "").Trim().ToUpperInvariant()).Where(c => c.StartsWith("MSK")).Distinct().ToList();
            if (list.Count == 0) return null;
            var r = await _db.Redemptions.AsNoTracking().FirstOrDefaultAsync(x => x.PosIntegrationId == i.Id && x.DiscountCode != null
                && list.Contains(x.DiscountCode) && x.Status == RedemptionStatus.Hold, ct);
            if (r is null) return null;
            var done = await _redemptions.ConfirmCore(r.Id, i.BusinessId, null, ct);
            return $"{done.Points} points redeemed with code {r.DiscountCode}.";
        }
        catch (Exception)
        {
            _db.ChangeTracker.Clear();
            return null;
        }
    }

    /// <summary>
    /// Called when a Shopify order is cancelled. If it was paid with a Maskhur code whose points were spent, they go back to the member.
    /// Never throws.
    /// </summary>
    public async Task<string?> ReverseByOrderCodes(PosIntegration i, IEnumerable<string> codes, CancellationToken ct)
    {
        try
        {
            var list = codes.Select(c => (c ?? "").Trim().ToUpperInvariant()).Where(c => c.StartsWith("MSK")).Distinct().ToList();
            if (list.Count == 0) return null;
            var r = await _db.Redemptions.AsNoTracking().FirstOrDefaultAsync(x => x.PosIntegrationId == i.Id && x.DiscountCode != null
                && list.Contains(x.DiscountCode) && x.Status == RedemptionStatus.Confirmed, ct);
            if (r is null) return null;
            var back = await _redemptions.ReverseConfirmedAsync(r.Id, i.BusinessId, "Order cancelled in Shopify, points returned", ct);
            return back ? $"{r.Points} redeemed points returned." : null;
        }
        catch (Exception)
        {
            _db.ChangeTracker.Clear();
            return null;
        }
    }

    private async Task<Guid> ResolveBranch(PosIntegration i, CancellationToken ct)
    {
        if (i.DefaultBranchId.HasValue && await _db.Branches.AsNoTracking().AnyAsync(b => b.Id == i.DefaultBranchId && b.BusinessId == i.BusinessId && b.IsActive, ct))
            return i.DefaultBranchId.Value;
        var first = await _db.Branches.AsNoTracking().Where(b => b.BusinessId == i.BusinessId && b.IsActive).OrderBy(b => b.CreatedAt).Select(b => (Guid?)b.Id).FirstOrDefaultAsync(ct);
        return first ?? throw new BadRequestException("This business has no active branch yet.");
    }
}