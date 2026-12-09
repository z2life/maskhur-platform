using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Loyalty.Dtos;
using Maskhur.Api.Modules.Loyalty.Services;

namespace Maskhur.Api.Modules.Loyalty.Controllers;

public class LoyaltyController : BaseApiController
{
    private readonly LoyaltyService _service;

    public LoyaltyController(LoyaltyService service) => _service = service;

    // ---------- rules overview (everything the portal's Loyalty page needs in one call) ----------

    [HttpGet("admin/loyalty/rules")]
    [RequirePermission(Permissions.LoyaltyView)]
    public async Task<ActionResult<ApiResponse<LoyaltyRulesDto>>> GetRules(CancellationToken ct)
        => Success(await _service.GetRules(ct));

    // ---------- earn rules (per category) ----------

    [HttpPost("admin/loyalty/earn-rules")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<ApiResponse<EarnRuleDto>>> CreateEarnRule([FromBody] EarnRuleRequestDto request, CancellationToken ct)
        => CreatedResult(await _service.CreateEarnRule(request, ct));

    [HttpPut("admin/loyalty/earn-rules/{id:guid}")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<ApiResponse<EarnRuleDto>>> UpdateEarnRule(Guid id, [FromBody] EarnRuleRequestDto request, CancellationToken ct)
        => Success(await _service.UpdateEarnRule(id, request, ct));

    // ---------- redeem rules and point value ----------

    [HttpGet("admin/loyalty/redeem-rules")]
    [RequirePermission(Permissions.LoyaltyView)]
    public async Task<ActionResult<ApiResponse<List<RedeemRuleDto>>>> GetRedeemRules(CancellationToken ct)
        => Success(await _service.GetRedeemRules(ct));

    [HttpPost("admin/loyalty/redeem-rules")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<ApiResponse<RedeemRuleDto>>> CreateRedeemRule([FromBody] RedeemRuleRequestDto request, CancellationToken ct)
        => CreatedResult(await _service.CreateRedeemRule(request, ct));

    [HttpPut("admin/loyalty/redeem-rules/{id:guid}")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<ApiResponse<RedeemRuleDto>>> UpdateRedeemRule(Guid id, [FromBody] RedeemRuleRequestDto request, CancellationToken ct)
        => Success(await _service.UpdateRedeemRule(id, request, ct));

    [HttpGet("admin/loyalty/point-settings")]
    [RequirePermission(Permissions.LoyaltyView)]
    public async Task<ActionResult<ApiResponse<PointSettingDto>>> GetPointSettings(CancellationToken ct)
        => Success(await _service.GetPointSettings(ct));

    [HttpPut("admin/loyalty/point-settings")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<ApiResponse<PointSettingDto>>> UpdatePointSettings([FromBody] PointSettingRequestDto request, CancellationToken ct)
        => Success(await _service.UpdatePointSettings(request, ct));

    // ---------- categories ----------

    [HttpGet("admin/loyalty/categories")]
    [RequirePermission(Permissions.LoyaltyView)]
    public async Task<ActionResult<ApiResponse<List<LoyaltyCategoryDto>>>> ListCategories(CancellationToken ct)
        => Success(await _service.ListCategories(ct));

    [HttpPost("admin/loyalty/categories")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<ApiResponse<LoyaltyCategoryDto>>> CreateCategory([FromBody] LoyaltyCategoryRequestDto request, CancellationToken ct)
        => CreatedResult(await _service.CreateCategory(request, ct));

    [HttpPut("admin/loyalty/categories/{id:guid}")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<ApiResponse<LoyaltyCategoryDto>>> UpdateCategory(Guid id, [FromBody] LoyaltyCategoryRequestDto request, CancellationToken ct)
        => Success(await _service.UpdateCategory(id, request, ct));

    // ---------- card levels (Blue, Silver, Gold, Platinum) ----------

    [HttpGet("admin/loyalty/tiers")]
    [RequirePermission(Permissions.LoyaltyView)]
    public async Task<ActionResult<ApiResponse<List<TierDto>>>> ListTiers(CancellationToken ct)
        => Success(await _service.ListTiers(ct));

    [HttpPut("admin/loyalty/tiers/{id:guid}")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<ApiResponse<TierDto>>> UpdateTier(Guid id, [FromBody] TierRequestDto request, CancellationToken ct)
        => Success(await _service.UpdateTier(id, request, ct));

    [HttpPost("admin/loyalty/tiers/reevaluate")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<ApiResponse<object>>> ReevaluateTiers(CancellationToken ct)
    {
        var moved = await _service.ReevaluateAllMembers(ct);
        return Success<object>(new { moved }, $"{moved} members moved up.");
    }

    /// <summary>Public: shown on the website and in the app before a member signs in.</summary>
    [HttpGet("loyalty/tiers")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<List<TierDto>>>> PublicTiers(CancellationToken ct)
        => Success(await _service.ListPublicTiers(ct));

    [HttpGet("loyalty/programme")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PublicProgrammeDto>>> PublicProgramme(CancellationToken ct)
        => Success(await _service.GetPublicProgramme(ct));

    [HttpGet("me/tier")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<MemberTierDto>>> MyTier(CancellationToken ct)
        => Success(await _service.GetMyTier(ct));

    [HttpGet("admin/members/{id:guid}/tier")]
    [RequirePermission(Permissions.WalletAdminView)]
    public async Task<ActionResult<ApiResponse<MemberTierDto>>> MemberTier(Guid id, CancellationToken ct)
        => Success(await _service.GetMemberTier(id, ct));

    // ---------- product code -> category ----------

    [HttpGet("admin/loyalty/products")]
    [RequirePermission(Permissions.LoyaltyView)]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductDto>>>> ListProducts([FromQuery] ProductQuery query, CancellationToken ct)
        => Success(await _service.ListProducts(query, ct));

    [HttpGet("pos/products/{code}")]
    [RequirePermission(Permissions.PosLookup)]
    public async Task<ActionResult<ApiResponse<PosProductDto>>> PosProduct(string code, CancellationToken ct)
        => Success(await _service.PosProduct(code, ct));

    [HttpPost("admin/loyalty/products")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<ApiResponse<ProductDto>>> CreateProduct([FromBody] ProductRequestDto request, CancellationToken ct)
        => CreatedResult(await _service.CreateProduct(request, ct));

    [HttpPut("admin/loyalty/products/{id:guid}")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<ApiResponse<ProductDto>>> UpdateProduct(Guid id, [FromBody] ProductRequestDto request, CancellationToken ct)
        => Success(await _service.UpdateProduct(id, request, ct));

    [HttpPost("admin/loyalty/products/apply-rules")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<ApiResponse<ApplyRulesResultDto>>> ApplyRules(CancellationToken ct)
        => Success(await _service.ApplyCategoryRules(ct));

    [HttpGet("admin/loyalty/products/summary")]
    [RequirePermission(Permissions.LoyaltyView)]
    public async Task<ActionResult<ApiResponse<ProductSummaryDto>>> ProductSummary(CancellationToken ct)
        => Success(await _service.ProductSummary(ct));

    [HttpPost("admin/loyalty/products/bulk")]
    [RequirePermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<ApiResponse<BulkProductsResultDto>>> BulkProducts([FromBody] BulkProductsRequestDto request, CancellationToken ct)
        => Success(await _service.BulkProducts(request, ct));
}
