using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Rewards.Dtos;
using Maskhur.Api.Modules.Rewards.Models;
using Maskhur.Api.Modules.Rewards.Services;

namespace Maskhur.Api.Modules.Rewards.Controllers;

/// <summary>Portal screens: set up the rewards and see the coupon codes.</summary>
public class RewardsController : BaseApiController
{
    private readonly CouponService _service;

    public RewardsController(CouponService service) => _service = service;

    [HttpGet("admin/rewards")]
    [RequirePermission(Permissions.LoyaltyView)]
    public async Task<ActionResult<ApiResponse<List<RewardDto>>>> List([FromQuery] Guid? businessId, CancellationToken ct) => Success(await _service.ListRewards(businessId, ct));

    [HttpPost("admin/rewards")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<ApiResponse<RewardDto>>> Create([FromBody] RewardRequestDto request, CancellationToken ct) => CreatedResult(await _service.CreateReward(request, ct));

    [HttpPut("admin/rewards/{id:guid}")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<ApiResponse<RewardDto>>> Update(Guid id, [FromBody] RewardRequestDto request, CancellationToken ct) => Success(await _service.UpdateReward(id, request, ct));

    [HttpGet("admin/coupons")]
    [RequirePermission(Permissions.LoyaltyView)]
    public async Task<ActionResult<ApiResponse<PagedResult<CouponDto>>>> Coupons([FromQuery] PagedQuery query, [FromQuery] CouponStatus? status, [FromQuery] Guid? businessId, CancellationToken ct)
        => Success(await _service.ListCoupons(query, status, businessId, ct));

    [HttpPost("admin/coupons/{id:guid}/cancel")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await _service.CancelByAdmin(id, ct);
        return Success("Coupon cancelled and the points returned.");
    }
}

/// <summary>Called by the Shopify website and the Odoo till, not by people. Every call carries the connection's X-Api-Key header.</summary>
public class ShopRewardsController : BaseApiController
{
    private const string KeyHeader = "X-Api-Key";
    private readonly ShopApiService _service;

    public ShopRewardsController(ShopApiService service) => _service = service;

    /// <summary>Points balance and the rewards the member can choose from.</summary>
    [HttpPost("integrations/shop/balance")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<ShopBalanceDto>>> Balance([FromHeader(Name = KeyHeader)] string? apiKey, [FromBody] ShopMemberDto request, CancellationToken ct)
        => Success(await _service.Balance(apiKey, request, ct));

    /// <summary>Apply: takes the points of one reward and returns the coupon code.</summary>
    [HttpPost("integrations/shop/coupons")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<ShopCouponDto>>> Apply([FromHeader(Name = KeyHeader)] string? apiKey, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        [FromBody] ShopCouponRequestDto request, CancellationToken ct)
        => CreatedResult(await _service.Apply(apiKey, idempotencyKey, request, ct));

    /// <summary>The member's codes that can still be used.</summary>
    [HttpPost("integrations/shop/coupons/mine")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<List<ShopCouponDto>>>> Mine([FromHeader(Name = KeyHeader)] string? apiKey, [FromBody] ShopMemberDto request, CancellationToken ct)
        => Success(await _service.MyCoupons(apiKey, request, ct));

    /// <summary>The till asks: is this code good, and how much does it take off this bill?</summary>
    [HttpPost("integrations/shop/coupons/validate")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<ShopValidateResultDto>>> Validate([FromHeader(Name = KeyHeader)] string? apiKey, [FromBody] ShopValidateRequestDto request, CancellationToken ct)
        => Success(await _service.Validate(apiKey, request, ct));

    /// <summary>The till reports that an order used the code (Shopify does this by itself through its webhook).</summary>
    [HttpPost("integrations/shop/coupons/{code}/use")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<ShopCouponDto>>> Use([FromHeader(Name = KeyHeader)] string? apiKey, string code, [FromBody] ShopUseRequestDto request, CancellationToken ct)
        => Success(await _service.Use(apiKey, code, request, ct));

    /// <summary>Cancel a code that was not used. The points go back.</summary>
    [HttpPost("integrations/shop/coupons/{code}/cancel")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<ShopCouponDto>>> Cancel([FromHeader(Name = KeyHeader)] string? apiKey, string code, CancellationToken ct)
        => Success(await _service.Cancel(apiKey, code, ct));
}