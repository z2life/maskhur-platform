using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Refunds.Dtos;
using Maskhur.Api.Modules.Refunds.Services;

namespace Maskhur.Api.Modules.Refunds.Controllers;

public class RefundsController : BaseApiController
{
    private readonly RefundsService _service;

    public RefundsController(RefundsService service) => _service = service;

    [HttpPost("pos/transactions/{id:guid}/refund")]
    [RequirePermission(Permissions.PosRefundsCreate)]
    public async Task<ActionResult<ApiResponse<RefundDto>>> RefundTransaction(Guid id, [FromBody] RefundRequestDto request, [FromHeader(Name = "Idempotency-Key")] string idempotencyKey, CancellationToken ct)
    {
        var result = await _service.RefundTransaction(id, request, idempotencyKey, ct);
        return Success(result);
    }

    [HttpGet("pos/refunds/{id:guid}")]
    [RequirePermission(Permissions.PosRefundsView)]
    public async Task<ActionResult<ApiResponse<RefundDto>>> GetRefund(Guid id, CancellationToken ct)
    {
        var result = await _service.GetRefund(id, ct);
        return Success(result);
    }

    [HttpPost("admin/points/adjustments")]
    [RequirePermission(Permissions.PointsAdjust)]
    public async Task<ActionResult<ApiResponse<PointAdjustmentDto>>> SubmitAdjustment([FromBody] PointAdjustmentRequestDto request, CancellationToken ct)
    {
        var result = await _service.SubmitAdjustment(request, ct);
        return CreatedResult(result);
    }

    [HttpGet("admin/points/adjustments")]
    [RequirePermission(Permissions.PointsAdjust)]
    public async Task<ActionResult<ApiResponse<PagedResult<PointAdjustmentDto>>>> ListAdjustments([FromQuery] PagedQuery query, CancellationToken ct)
    {
        var result = await _service.ListAdjustments(query, ct);
        return Success(result);
    }

    [HttpPost("admin/points/adjustments/{id:guid}/approve")]
    [RequirePermission(Permissions.PointsAdjustApprove)]
    public async Task<ActionResult<ApiResponse<PointAdjustmentDto>>> ApproveAdjustment(Guid id, [FromBody] ReviewAdjustmentDto request, CancellationToken ct)
    {
        var result = await _service.ApproveAdjustment(id, request, ct);
        return Success(result);
    }

    [HttpPost("admin/points/adjustments/{id:guid}/reject")]
    [RequirePermission(Permissions.PointsAdjustApprove)]
    public async Task<ActionResult<ApiResponse<PointAdjustmentDto>>> RejectAdjustment(Guid id, [FromBody] ReviewAdjustmentDto request, CancellationToken ct)
    {
        var result = await _service.RejectAdjustment(id, request, ct);
        return Success(result);
    }
}
