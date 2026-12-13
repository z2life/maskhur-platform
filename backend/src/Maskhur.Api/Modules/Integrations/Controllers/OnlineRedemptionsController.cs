using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Redemptions.Dtos;
using Maskhur.Api.Modules.Redemptions.Services;

namespace Maskhur.Api.Modules.Redemptions.Controllers;

/// <summary>Member-started redemption for online (Shopify) orders.</summary>
public class OnlineRedemptionsController : BaseApiController
{
    private readonly OnlineRedemptionService _service;

    public OnlineRedemptionsController(OnlineRedemptionService service) => _service = service;

    /// <summary>Online shops where this member can use points.</summary>
    [HttpGet("me/online-shops")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<List<OnlineShopDto>>>> ListShops(CancellationToken ct)
        => Success(await _service.ListShops(ct));

    /// <summary>Holds the points and returns a one-time discount code (valid 30 minutes) to use at the online checkout.</summary>
    [HttpPost("me/redemptions/online")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<RedemptionDto>>> Create([FromBody] OnlineRedeemRequestDto request, [FromHeader(Name = "Idempotency-Key")] string idempotencyKey, CancellationToken ct)
        => Success(await _service.Create(request, idempotencyKey, ct));
}