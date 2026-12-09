using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Offers.Dtos;
using Maskhur.Api.Modules.Offers.Services;

namespace Maskhur.Api.Modules.Offers.Controllers;

public class OffersController : BaseApiController
{
    private readonly OffersService _service;

    public OffersController(OffersService service) => _service = service;

    [HttpPost("admin/offers")]
    [RequirePermission(Permissions.OffersCreate)]
    public async Task<ActionResult<ApiResponse<OfferDto>>> CreateOffer([FromBody] OfferRequestDto request, CancellationToken ct)
    {
        var result = await _service.CreateOffer(request, ct);
        return CreatedResult(result);
    }

    [HttpGet("offers")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<OfferDto>>>> ListActiveOffers([FromQuery] PagedQuery query, CancellationToken ct)
    {
        var result = await _service.ListActiveOffers(query, ct);
        return Success(result);
    }

    [HttpGet("offers/{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<OfferDto>>> GetOffer(Guid id, CancellationToken ct)
    {
        var result = await _service.GetOffer(id, ct);
        return Success(result);
    }

    [HttpPut("admin/offers/{id:guid}")]
    [RequirePermission(Permissions.OffersUpdate)]
    public async Task<ActionResult<ApiResponse<OfferDto>>> UpdateOffer(Guid id, [FromBody] OfferRequestDto request, CancellationToken ct)
    {
        var result = await _service.UpdateOffer(id, request, ct);
        return Success(result);
    }

    [HttpPost("admin/offers/{id:guid}/submit")]
    [RequirePermission(Permissions.OffersUpdate)]
    public async Task<ActionResult<ApiResponse<OfferDto>>> SubmitOffer(Guid id, CancellationToken ct)
    {
        var result = await _service.SubmitOffer(id, ct);
        return CreatedResult(result);
    }

    [HttpPost("admin/offers/{id:guid}/approve")]
    [RequirePermission(Permissions.OffersApprove)]
    public async Task<ActionResult<ApiResponse<OfferDto>>> ApproveOffer(Guid id, [FromBody] ReviewOfferDto request, CancellationToken ct)
    {
        var result = await _service.ApproveOffer(id, request, ct);
        return Success(result);
    }

    [HttpPost("admin/offers/{id:guid}/reject")]
    [RequirePermission(Permissions.OffersApprove)]
    public async Task<ActionResult<ApiResponse<OfferDto>>> RejectOffer(Guid id, [FromBody] ReviewOfferDto request, CancellationToken ct)
    {
        var result = await _service.RejectOffer(id, request, ct);
        return Success(result);
    }

    [HttpGet("admin/banners")]
    [RequirePermission(Permissions.BannersManage)]
    public async Task<ActionResult<ApiResponse<List<BannerDto>>>> ListBanners(CancellationToken ct)
    {
        var result = await _service.ListBanners(ct);
        return Success(result);
    }

    [HttpPost("admin/banners")]
    [RequirePermission(Permissions.BannersManage)]
    public async Task<ActionResult<ApiResponse<BannerDto>>> CreateBanner([FromBody] BannerRequestDto request, CancellationToken ct)
    {
        var result = await _service.CreateBanner(request, ct);
        return CreatedResult(result);
    }

    [HttpGet("banners")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<List<BannerDto>>>> ListActiveBanners(CancellationToken ct)
        => Success(await _service.ListActiveBanners(ct));

    [HttpPut("admin/banners/{id:guid}")]
    [RequirePermission(Permissions.BannersManage)]
    public async Task<ActionResult<ApiResponse<BannerDto>>> UpdateBanner(Guid id, [FromBody] BannerRequestDto request, CancellationToken ct)
        => Success(await _service.UpdateBanner(id, request, ct));

    [HttpGet("admin/offers")]
    [RequirePermission(Permissions.OffersUpdate)]
    public async Task<ActionResult<ApiResponse<PagedResult<OfferDto>>>> ListAdminOffers([FromQuery] PagedQuery query, [FromQuery] Maskhur.Api.Common.OfferStatus? status, CancellationToken ct)
        => Success(await _service.ListAdminOffers(query, status, ct));
}
