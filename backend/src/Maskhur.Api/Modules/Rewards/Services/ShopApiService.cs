using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Earning.Dtos;
using Maskhur.Api.Modules.Earning.Services;
using Maskhur.Api.Modules.Integrations.Models;
using Maskhur.Api.Modules.Integrations.Services;
using Maskhur.Api.Modules.Members.Models;
using Maskhur.Api.Modules.Rewards.Dtos;
using Maskhur.Api.Modules.Rewards.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Rewards.Services;

/// <summary>
/// What a shop screen (Shopify website, Odoo till) calls: see the balance and the rewards, press Apply to get a coupon code,
/// check a code, report that it was used. Every call carries the connection's X-Api-Key.
/// </summary>
public class ShopApiService
{
    private readonly AppDbContext _db;
    private readonly PosApiService _pos;
    private readonly EarningService _earning;
    private readonly CouponService _coupons;

    public ShopApiService(AppDbContext db, PosApiService pos, EarningService earning, CouponService coupons)
    {
        _db = db; _pos = pos; _earning = earning; _coupons = coupons;
    }

    private async Task<(PosIntegration I, Guid? Branch, Member Member)> Who(string? apiKey, ShopMemberDto request, CancellationToken ct)
    {
        var (i, branch) = await _pos.Scope(await _pos.Authenticate(apiKey, ct), request.BranchId, request.ShopId, ct);
        if (string.IsNullOrWhiteSpace(request.Barcode) && string.IsNullOrWhiteSpace(request.PhoneNumber))
            throw new BadRequestException("Send the member's phone number or card number.");
        var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.Barcode, PhoneNumber = request.PhoneNumber }, false, ct);
        return (i, branch, member);
    }

    /// <summary>Points and the rewards the member can choose from. No bill amount is needed.</summary>
    public async Task<ShopBalanceDto> Balance(string? apiKey, ShopMemberDto request, CancellationToken ct)
    {
        var (i, _, member) = await Who(apiKey, request, ct);
        var wallet = await _db.PointsWallets.AsNoTracking().FirstOrDefaultAsync(w => w.MemberId == member.Id, ct);
        var have = wallet?.AvailablePoints ?? 0;
        var rewards = await _db.Rewards.AsNoTracking().Where(r => r.BusinessId == i.BusinessId && r.IsActive).OrderBy(r => r.PointsCost).ToListAsync(ct);
        return new ShopBalanceDto
        {
            MemberId = member.Id, FullName = member.FullName, MembershipNumber = member.MembershipNumber, Barcode = MembershipNumberHelper.ToBarcode(member.MembershipNumber),
            AvailablePoints = have, PendingPoints = wallet?.PendingPoints ?? 0,
            Rewards = rewards.Select(r => new ShopRewardDto
            {
                Id = r.Id, Name = r.Name, Description = r.Description, PointsCost = r.PointsCost, Type = r.Type, Value = r.Value, MinPurchase = r.MinPurchase, ValidDays = r.ValidDays,
                CanAfford = have >= r.PointsCost, Summary = CouponService.Summary(r.Type, r.Value)
            }).ToList()
        };
    }

    /// <summary>The Apply button: takes the points and returns the code.</summary>
    public async Task<ShopCouponDto> Apply(string? apiKey, string? idempotencyKey, ShopCouponRequestDto request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("Send an Idempotency-Key header (a new unique value for each press of Apply), so a retry cannot make two codes.");
        var (i, branch, member) = await Who(apiKey, request, ct);
        var (coupon, balance) = await _coupons.Issue(i, branch, member, request.RewardId, idempotencyKey, ct);
        return CouponService.ToShop(coupon, balance);
    }

    /// <summary>Codes this member has not used yet.</summary>
    public async Task<List<ShopCouponDto>> MyCoupons(string? apiKey, ShopMemberDto request, CancellationToken ct)
    {
        var (i, _, member) = await Who(apiKey, request, ct);
        var allowed = await _coupons.AllowedBusinesses(i, ct);
        var rows = await _db.Coupons.AsNoTracking().Where(c => c.MemberId == member.Id && allowed.Contains(c.BusinessId) && c.Status == CouponStatus.Active && c.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(c => c.CreatedAt).Take(50).ToListAsync(ct);
        return rows.Select(c => CouponService.ToShop(c, null)).ToList();
    }

    public async Task<ShopValidateResultDto> Validate(string? apiKey, ShopValidateRequestDto request, CancellationToken ct)
    {
        var i = await _pos.Authenticate(apiKey, ct);
        return await _coupons.Validate(i, request.Code, request.BillAmount, ct);
    }

    public async Task<ShopCouponDto> Use(string? apiKey, string code, ShopUseRequestDto request, CancellationToken ct)
        => await _coupons.Use(await _pos.Authenticate(apiKey, ct), code, request.ExternalOrderId, ct);

    public async Task<ShopCouponDto> Cancel(string? apiKey, string code, CancellationToken ct)
        => await _coupons.Cancel(await _pos.Authenticate(apiKey, ct), code, ct);
}