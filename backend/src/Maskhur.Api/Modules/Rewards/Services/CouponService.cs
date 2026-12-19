using System.Security.Cryptography;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Modules.Audit.Services;
using Maskhur.Api.Modules.CardNotifications.Models;
using Maskhur.Api.Modules.Integrations.Models;
using Maskhur.Api.Modules.Integrations.Services;
using Maskhur.Api.Modules.Members.Models;
using Maskhur.Api.Modules.Rewards.Dtos;
using Maskhur.Api.Modules.Rewards.Models;
using Maskhur.Api.Modules.Wallet.Services;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Rewards.Services;

/// <summary>
/// Rewards (set by the admin) and the coupon codes made from them.
/// The points are taken the moment a code is made and come back if the code is cancelled, expires unused, or its order is cancelled.
/// </summary>
public class CouponService
{
    public const string Prefix = "RW";
    private readonly AppDbContext _db;
    private readonly LedgerService _ledger;
    private readonly ShopifyClient _shopify;
    private readonly SecretProtector _secrets;
    private readonly AuditService _audit;

    public CouponService(AppDbContext db, LedgerService ledger, ShopifyClient shopify, SecretProtector secrets, AuditService audit)
    {
        _db = db; _ledger = ledger; _shopify = shopify; _secrets = secrets; _audit = audit;
    }

    public static string Summary(RewardType type, decimal value) =>
        type == RewardType.Amount ? $"{value:0.000} KWD off" : $"{value:0.##}% off";

    /// <summary>How much of this bill the code takes off.</summary>
    public static decimal DiscountFor(RewardType type, decimal value, decimal bill)
    {
        if (bill <= 0) return 0;
        var d = type == RewardType.Amount ? Math.Min(value, bill) : Math.Round(bill * Math.Min(value, 100m) / 100m, 3, MidpointRounding.AwayFromZero);
        return Math.Min(d, bill);
    }

    // ------------------------------------------------------------------ rewards (admin)

    private static RewardDto ToDto(Reward r) => new()
    {
        Id = r.Id, BusinessId = r.BusinessId, Name = r.Name, Description = r.Description, PointsCost = r.PointsCost, Type = r.Type, Value = r.Value,
        MinPurchase = r.MinPurchase, ValidDays = r.ValidDays, IsActive = r.IsActive, Summary = Summary(r.Type, r.Value)
    };

    public async Task<List<RewardDto>> ListRewards(Guid? businessId, CancellationToken ct)
    {
        var q = _db.Rewards.AsNoTracking().AsQueryable();
        if (businessId.HasValue) q = q.Where(r => r.BusinessId == businessId.Value);
        return (await q.OrderBy(r => r.BusinessId).ThenBy(r => r.PointsCost).ToListAsync(ct)).Select(ToDto).ToList();
    }

    public async Task<RewardDto> CreateReward(RewardRequestDto request, CancellationToken ct)
    {
        await CheckReward(request, ct);
        var r = new Reward { BusinessId = request.BusinessId };
        Apply(r, request);
        _db.Rewards.Add(r);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("reward.created", nameof(Reward), r.Id, null, request, ct);
        return ToDto(r);
    }

    public async Task<RewardDto> UpdateReward(Guid id, RewardRequestDto request, CancellationToken ct)
    {
        var r = await _db.Rewards.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Reward not found.");
        await CheckReward(request, ct);
        r.BusinessId = request.BusinessId;   // codes already made keep the old terms (they carry their own copy)
        Apply(r, request);
        r.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("reward.updated", nameof(Reward), r.Id, null, request, ct);
        return ToDto(r);
    }

    private async Task CheckReward(RewardRequestDto request, CancellationToken ct)
    {
        if (!await _db.Businesses.AnyAsync(b => b.Id == request.BusinessId, ct)) throw new BadRequestException("Choose a business.");
        if (request.Type == RewardType.Percent && request.Value > 100) throw new BadRequestException("A percentage cannot be more than 100.");
        if (request.PointsCost <= 0) throw new BadRequestException("The points cost must be more than zero.");
    }

    private static void Apply(Reward r, RewardRequestDto q)
    {
        r.Name = q.Name.Trim(); r.Description = string.IsNullOrWhiteSpace(q.Description) ? null : q.Description.Trim();
        r.PointsCost = q.PointsCost; r.Type = q.Type; r.Value = q.Value;
        r.MinPurchase = q.MinPurchase is > 0 ? q.MinPurchase : null;
        r.ValidDays = q.ValidDays; r.IsActive = q.IsActive;
    }

    // ------------------------------------------------------------------ coupons (admin)

    public async Task<PagedResult<CouponDto>> ListCoupons(PagedQuery paging, CouponStatus? status, Guid? businessId, CancellationToken ct)
    {
        var q = from c in _db.Coupons.AsNoTracking() join m in _db.Members.AsNoTracking() on c.MemberId equals m.Id select new { c, m };
        if (status.HasValue) q = q.Where(x => x.c.Status == status.Value);
        if (businessId.HasValue) q = q.Where(x => x.c.BusinessId == businessId.Value);
        if (!string.IsNullOrWhiteSpace(paging.Search))
        {
            var s = paging.Search.Trim();
            q = q.Where(x => x.c.Code.Contains(s) || x.m.FullName.Contains(s) || x.m.MembershipNumber.Contains(s) || x.m.PhoneNumber.Contains(s));
        }
        var page = Math.Max(1, paging.Page); var size = Math.Clamp(paging.PageSize, 1, 100);
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.c.CreatedAt).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new PagedResult<CouponDto>
        {
            Page = page, PageSize = size, TotalCount = total,
            Items = rows.Select(x => new CouponDto
            {
                Id = x.c.Id, Code = x.c.Code, BusinessId = x.c.BusinessId, MemberId = x.c.MemberId, MemberName = x.m.FullName, MembershipNumber = x.m.MembershipNumber,
                RewardName = x.c.RewardName, PointsSpent = x.c.PointsSpent, Type = x.c.Type, Value = x.c.Value, MinPurchase = x.c.MinPurchase,
                ExpiresAt = x.c.ExpiresAt, Status = x.c.Status, UsedAt = x.c.UsedAt, ExternalOrderId = x.c.ExternalOrderId, CreatedAt = x.c.CreatedAt
            }).ToList()
        };
    }

    /// <summary>Admin cancels a code that was not used yet: the points go back to the member.</summary>
    public async Task CancelByAdmin(Guid id, CancellationToken ct)
    {
        var c = await _db.Coupons.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Coupon not found.");
        if (c.Status != CouponStatus.Active) throw new BadRequestException("Only a code that is still unused can be cancelled.");
        await DeactivateRemote(c, ct);
        await RefundAsync(c.Id, CouponStatus.Cancelled, "Coupon cancelled, points returned", true, ct);
        await _audit.LogAsync("coupon.cancelled", nameof(Coupon), c.Id, null, new { c.Code }, ct);
    }

    // ------------------------------------------------------------------ making a code

    private static string NewCode()
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";   // no 0/O or 1/I, so a code is easy to read out and type
        var chars = new char[8];
        for (var k = 0; k < chars.Length; k++) chars[k] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
        return Prefix + new string(chars);
    }

    public async Task<(Coupon Coupon, long Balance)> Issue(PosIntegration i, Guid? branchId, Member member, Guid rewardId, string idempotencyKey, CancellationToken ct)
    {
        var key = idempotencyKey.Trim();
        var again = await _db.Coupons.AsNoTracking().FirstOrDefaultAsync(c => c.PosIntegrationId == i.Id && c.IdempotencyKey == key, ct);
        if (again is not null)
        {
            if (again.MemberId != member.Id || again.RewardId != rewardId) throw new ConflictException("This Idempotency-Key was already used for a different request.");
            return (again, await AvailableOf(member.Id, ct));
        }

        if (member.Status != MemberStatus.Active) throw new ForbiddenException("This membership is not active.");
        var reward = await _db.Rewards.AsNoTracking().FirstOrDefaultAsync(r => r.Id == rewardId && r.BusinessId == i.BusinessId, ct)
            ?? throw new NotFoundException("This reward does not exist for this business.");
        if (!reward.IsActive) throw new BadRequestException("This reward is not available any more.");

        var have = await AvailableOf(member.Id, ct);
        if (have < reward.PointsCost) throw new BadRequestException($"Not enough points: you have {have:N0} and this reward needs {reward.PointsCost:N0}.");

        var coupon = new Coupon
        {
            BusinessId = i.BusinessId, BranchId = branchId, MemberId = member.Id, RewardId = reward.Id, PosIntegrationId = i.Id, Code = NewCode(), RewardName = reward.Name,
            PointsSpent = reward.PointsCost, Type = reward.Type, Value = reward.Value, MinPurchase = reward.MinPurchase,
            ExpiresAt = DateTime.UtcNow.AddDays(Math.Max(1, reward.ValidDays)), Status = CouponStatus.Active, IdempotencyKey = key
        };

        long balance;
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            _db.Coupons.Add(coupon);
            await _db.SaveChangesAsync(ct);
            await _ledger.PostAsync(member.Id, LedgerEntryType.RedemptionHold, reward.PointsCost, i.BusinessId, branchId, "Coupon", coupon.Id, $"Points set aside for: {reward.Name}", null, ct);
            var spent = await _ledger.PostAsync(member.Id, LedgerEntryType.Redeemed, reward.PointsCost, i.BusinessId, branchId, "Coupon", coupon.Id, $"Coupon {coupon.Code}: {reward.Name}", null, ct);
            balance = spent.BalanceAfter;
            _db.Notifications.Add(new Notification
            {
                MemberId = member.Id, Channel = NotificationChannel.InApp, Title = "Your coupon is ready",
                Body = $"{reward.PointsCost:N0} points were used for {reward.Name} ({Summary(reward.Type, reward.Value)}). Code {coupon.Code}, valid until {coupon.ExpiresAt:yyyy-MM-dd}."
            });
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            _db.ChangeTracker.Clear();
            var saved = await _db.Coupons.AsNoTracking().FirstOrDefaultAsync(c => c.PosIntegrationId == i.Id && c.IdempotencyKey == key, ct);
            if (saved is not null && saved.MemberId == member.Id && saved.RewardId == rewardId) return (saved, await AvailableOf(member.Id, ct));
            throw new ConflictException("The code could not be made. Please try again.");
        }

        // Shopify has to know the code, otherwise the shopper cannot use it at checkout. If that fails the points go straight back.
        if (i.Provider == PosProvider.Shopify)
        {
            try
            {
                var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection in the portal.");
                await _shopify.CreateDiscountCode(i.BaseUrl, token, coupon.Code, coupon.Type == RewardType.Amount ? coupon.Value : 0m, coupon.ExpiresAt, ct, coupon.MinPurchase,
                    coupon.Type == RewardType.Percent ? coupon.Value : null);
            }
            catch (AppException)
            {
                await RefundAsync(coupon.Id, CouponStatus.Cancelled, "The shop could not create the code, points returned", true, ct);
                throw;
            }
            catch (Exception)
            {
                await RefundAsync(coupon.Id, CouponStatus.Cancelled, "The shop could not create the code, points returned", true, ct);
                throw new BadRequestException("The shop could not create the discount code. Your points were returned. Please try again.");
            }
        }
        return (coupon, balance);
    }

    private async Task<long> AvailableOf(Guid memberId, CancellationToken ct) =>
        await _db.PointsWallets.AsNoTracking().Where(w => w.MemberId == memberId).Select(w => w.AvailablePoints).FirstOrDefaultAsync(ct);

    // ------------------------------------------------------------------ looking a code up

    /// <summary>The businesses this connection may touch: its own, plus every business of its mapped shops.</summary>
    public async Task<HashSet<Guid>> AllowedBusinesses(PosIntegration i, CancellationToken ct)
    {
        var set = (await _db.PosShops.AsNoTracking().Where(s => s.PosIntegrationId == i.Id).Select(s => s.BusinessId).ToListAsync(ct)).ToHashSet();
        set.Add(i.BusinessId);
        return set;
    }

    private async Task<Coupon?> Find(PosIntegration i, string code, CancellationToken ct)
    {
        var c = (code ?? "").Trim().ToUpperInvariant();
        if (c.Length == 0) return null;
        var coupon = await _db.Coupons.AsNoTracking().FirstOrDefaultAsync(x => x.Code == c, ct);
        if (coupon is null) return null;
        return (await AllowedBusinesses(i, ct)).Contains(coupon.BusinessId) ? coupon : null;
    }

    private async Task<Coupon> ExpireIfDue(Coupon c, CancellationToken ct)
    {
        if (c.Status == CouponStatus.Active && c.ExpiresAt <= DateTime.UtcNow)
        {
            await RefundAsync(c.Id, CouponStatus.Expired, "Coupon expired unused, points returned", true, ct);
            return await _db.Coupons.AsNoTracking().FirstAsync(x => x.Id == c.Id, ct);
        }
        return c;
    }

    public async Task<ShopValidateResultDto> Validate(PosIntegration i, string code, decimal? bill, CancellationToken ct)
    {
        var c = await Find(i, code, ct);
        if (c is null) return new ShopValidateResultDto { Valid = false, Message = "This code is not valid." };
        c = await ExpireIfDue(c, ct);
        var r = new ShopValidateResultDto { Code = c.Code, Type = c.Type, Value = c.Value, MinPurchase = c.MinPurchase, ExpiresAt = c.ExpiresAt };
        if (c.Status == CouponStatus.Used) { r.Message = "This code was already used."; return r; }
        if (c.Status == CouponStatus.Cancelled) { r.Message = "This code was cancelled."; return r; }
        if (c.Status == CouponStatus.Expired) { r.Message = "This code has expired."; return r; }
        if (bill.HasValue && c.MinPurchase.HasValue && bill.Value < c.MinPurchase.Value)
        {
            r.Message = $"This code needs a bill of at least {c.MinPurchase.Value:0.000} KWD.";
            return r;
        }
        r.Valid = true;
        r.Message = Summary(c.Type, c.Value);
        if (bill.HasValue) r.DiscountAmount = DiscountFor(c.Type, c.Value, bill.Value);
        return r;
    }

    // ------------------------------------------------------------------ the code was used / the order was cancelled

    /// <summary>The till reports that the order used the code. Sending the same order again is harmless.</summary>
    public async Task<ShopCouponDto> Use(PosIntegration i, string code, string externalOrderId, CancellationToken ct)
    {
        var found = await Find(i, code, ct) ?? throw new NotFoundException("This code is not valid.");
        found = await ExpireIfDue(found, ct);
        var order = externalOrderId.Trim();
        if (found.Status == CouponStatus.Used)
        {
            if (found.ExternalOrderId == order) return ToShop(found, null);
            throw new ConflictException("This code was already used on another order.");
        }
        if (found.Status != CouponStatus.Active) throw new BadRequestException(found.Status == CouponStatus.Expired ? "This code has expired." : "This code was cancelled.");
        var c = await _db.Coupons.FirstAsync(x => x.Id == found.Id, ct);
        c.Status = CouponStatus.Used; c.UsedAt = DateTime.UtcNow; c.ExternalOrderId = order; c.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return ToShop(c, null);
    }

    /// <summary>Shopify order created: every Maskhur coupon on the order becomes Used. Never throws.</summary>
    public async Task<string?> MarkUsedByOrder(PosIntegration i, IEnumerable<string> codes, string? orderId, CancellationToken ct)
    {
        try
        {
            var list = Normalise(codes);
            if (list.Count == 0) return null;
            var allowed = await AllowedBusinesses(i, ct);
            var rows = await _db.Coupons.Where(c => list.Contains(c.Code) && allowed.Contains(c.BusinessId) && c.Status == CouponStatus.Active).ToListAsync(ct);
            if (rows.Count == 0) return null;
            foreach (var c in rows) { c.Status = CouponStatus.Used; c.UsedAt = DateTime.UtcNow; c.ExternalOrderId = orderId; c.UpdatedAt = DateTime.UtcNow; }
            await _db.SaveChangesAsync(ct);
            return $"Coupon {string.Join(", ", rows.Select(r => r.Code))} marked as used.";
        }
        catch (Exception) { _db.ChangeTracker.Clear(); return null; }
    }

    /// <summary>Shopify order cancelled: the points of the coupon it used go back to the member. Never throws.</summary>
    public async Task<string?> ReleaseByOrder(PosIntegration i, IEnumerable<string> codes, string? orderId, CancellationToken ct)
    {
        try
        {
            var list = Normalise(codes);
            if (list.Count == 0 || string.IsNullOrEmpty(orderId)) return null;
            var allowed = await AllowedBusinesses(i, ct);
            var ids = await _db.Coupons.AsNoTracking().Where(c => list.Contains(c.Code) && allowed.Contains(c.BusinessId) && c.Status == CouponStatus.Used && c.ExternalOrderId == orderId)
                .Select(c => c.Id).ToListAsync(ct);
            var back = 0;
            foreach (var id in ids)
                if (await RefundAsync(id, CouponStatus.Cancelled, "Order cancelled, coupon points returned", false, ct)) back++;
            return back == 0 ? null : $"{back} coupon(s) cancelled and the points returned.";
        }
        catch (Exception) { _db.ChangeTracker.Clear(); return null; }
    }

    private static List<string> Normalise(IEnumerable<string> codes) =>
        codes.Select(c => (c ?? "").Trim().ToUpperInvariant()).Where(c => c.StartsWith(Prefix)).Distinct().ToList();

    // ------------------------------------------------------------------ giving the points back

    /// <summary>The member (or the shop on their behalf) cancels a code that was not used.</summary>
    public async Task<ShopCouponDto> Cancel(PosIntegration i, string code, CancellationToken ct)
    {
        var found = await Find(i, code, ct) ?? throw new NotFoundException("This code is not valid.");
        if (found.Status == CouponStatus.Cancelled || found.Status == CouponStatus.Expired) return ToShop(found, null);
        if (found.Status == CouponStatus.Used) throw new ConflictException("This code was already used. Cancel the order instead.");
        await DeactivateRemote(found, ct);
        await RefundAsync(found.Id, CouponStatus.Cancelled, "Coupon cancelled, points returned", true, ct);
        return ToShop(await _db.Coupons.AsNoTracking().FirstAsync(x => x.Id == found.Id, ct), await AvailableOf(found.MemberId, ct));
    }

    /// <summary>Codes nobody used before they ran out: points return to the member. Called by the background worker.</summary>
    public async Task<int> ExpireDueAsync(CancellationToken ct)
    {
        var ids = await _db.Coupons.AsNoTracking().Where(c => c.Status == CouponStatus.Active && c.ExpiresAt <= DateTime.UtcNow).OrderBy(c => c.ExpiresAt).Select(c => c.Id).Take(100).ToListAsync(ct);
        var n = 0;
        foreach (var id in ids)
        {
            try { if (await RefundAsync(id, CouponStatus.Expired, "Coupon expired unused, points returned", true, ct)) n++; }
            catch (Exception) { _db.ChangeTracker.Clear(); }
        }
        return n;
    }

    private async Task<bool> RefundAsync(Guid couponId, CouponStatus newStatus, string reason, bool onlyActive, CancellationToken ct)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var c = await _db.Coupons.FirstOrDefaultAsync(x => x.Id == couponId, ct);
        if (c is null) return false;
        if (c.Status == CouponStatus.Cancelled || c.Status == CouponStatus.Expired) return false;   // already returned
        if (onlyActive && c.Status != CouponStatus.Active) return false;
        if (await _db.PointsLedgerEntries.AnyAsync(e => e.ReferenceType == "Coupon" && e.ReferenceId == c.Id && e.EntryType == LedgerEntryType.RedemptionReversed, ct)) return false;
        await _ledger.PostAsync(c.MemberId, LedgerEntryType.RedemptionReversed, c.PointsSpent, c.BusinessId, c.BranchId, "Coupon", c.Id, reason, null, ct);
        c.Status = newStatus; c.CancelledAt = DateTime.UtcNow; c.UpdatedAt = DateTime.UtcNow;
        _db.Notifications.Add(new Notification
        {
            MemberId = c.MemberId, Channel = NotificationChannel.InApp, Title = "Points returned",
            Body = $"{c.PointsSpent:N0} points were returned to your wallet ({(newStatus == CouponStatus.Expired ? "the coupon expired unused" : "the coupon was cancelled")})."
        });
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    /// <summary>Best effort: switches the Shopify discount code off so a cancelled code cannot still be used.</summary>
    private async Task DeactivateRemote(Coupon c, CancellationToken ct)
    {
        try
        {
            if (c.PosIntegrationId is null) return;
            var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == c.PosIntegrationId, ct);
            if (i is null || i.Provider != PosProvider.Shopify) return;
            var token = _secrets.Unprotect(i.CredentialProtected);
            if (token is null) return;
            if (!await _shopify.DeactivateDiscountCode(i.BaseUrl, token, c.Code, ct))
                throw new BadRequestException("Shopify could not switch the code off just now. Please try again.");
        }
        catch (AppException) { throw; }
        catch (Exception) { }
    }

    public static ShopCouponDto ToShop(Coupon c, long? balance) => new()
    {
        Code = c.Code, RewardName = c.RewardName, Type = c.Type, Value = c.Value, MinPurchase = c.MinPurchase, ExpiresAt = c.ExpiresAt, Status = c.Status,
        PointsSpent = c.PointsSpent, BalanceAfter = balance, Summary = Summary(c.Type, c.Value), UsedAt = c.UsedAt
    };
}