using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Redemptions.Dtos;
using Maskhur.Api.Modules.Redemptions.Services;

namespace Maskhur.Api.Modules.Redemptions.Controllers;

public class RedemptionsController : BaseApiController
{
    private readonly RedemptionsService _service;

    public RedemptionsController(RedemptionsService service) => _service = service;

    [HttpPost("pos/redemptions")]
    [RequirePermission(Permissions.PosRedemptionsCreate)]
    public async Task<ActionResult<ApiResponse<RedemptionDto>>> CreateHold([FromBody] CreateRedemptionDto request, [FromHeader(Name = "Idempotency-Key")] string idempotencyKey, CancellationToken ct)
    {
        var result = await _service.CreateHold(request, idempotencyKey, ct);
        return CreatedResult(result);
    }

    [HttpGet("pos/redemptions/{id:guid}")]
    [RequirePermission(Permissions.PosRedemptionsView)]
    public async Task<ActionResult<ApiResponse<RedemptionDto>>> GetRedemption(Guid id, CancellationToken ct)
    {
        var result = await _service.GetRedemption(id, ct);
        return Success(result);
    }

    [HttpPost("pos/redemptions/{id:guid}/confirm")]
    [RequirePermission(Permissions.PosRedemptionsConfirm)]
    public async Task<ActionResult<ApiResponse<RedemptionDto>>> ConfirmAtPos(Guid id, CancellationToken ct)
    {
        var result = await _service.ConfirmAtPos(id, ct);
        return Success(result);
    }

    [HttpPost("pos/redemptions/{id:guid}/cancel")]
    [RequirePermission(Permissions.PosRedemptionsCreate)]
    public async Task<ActionResult<ApiResponse<RedemptionDto>>> CancelHold(Guid id, CancellationToken ct)
    {
        var result = await _service.CancelHold(id, ct);
        return Success(result);
    }

    [HttpPost("me/redemptions/{id:guid}/confirm")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<RedemptionDto>>> MemberConfirm(Guid id, CancellationToken ct)
    {
        var result = await _service.MemberConfirm(id, ct);
        return Success(result);
    }

    [HttpGet("me/redemptions")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<PagedResult<RedemptionDto>>>> ListMyRedemptions([FromQuery] PagedQuery query, CancellationToken ct)
    {
        var result = await _service.ListMyRedemptions(query, ct);
        return Success(result);
    }
}
