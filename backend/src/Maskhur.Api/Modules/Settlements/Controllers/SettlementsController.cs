using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Settlements.Dtos;
using Maskhur.Api.Modules.Settlements.Services;

namespace Maskhur.Api.Modules.Settlements.Controllers;

public class SettlementsController : BaseApiController
{
    private readonly SettlementsService _service;

    public SettlementsController(SettlementsService service) => _service = service;

    [HttpGet("admin/settlements")]
    [RequirePermission(Permissions.SettlementsView)]
    public async Task<ActionResult<ApiResponse<PagedResult<SettlementDto>>>> ListSettlements([FromQuery] PagedQuery query, CancellationToken ct)
    {
        var result = await _service.ListSettlements(query, ct);
        return Success(result);
    }

    [HttpPost("admin/settlements/generate")]
    [RequirePermission(Permissions.SettlementsGenerate)]
    public async Task<ActionResult<ApiResponse<List<SettlementDto>>>> GenerateSettlements([FromBody] GenerateSettlementDto request, CancellationToken ct)
    {
        var result = await _service.GenerateSettlements(request, ct);
        return Success(result);
    }

    [HttpGet("admin/settlements/{id:guid}")]
    [RequirePermission(Permissions.SettlementsView)]
    public async Task<ActionResult<ApiResponse<SettlementDto>>> GetSettlement(Guid id, CancellationToken ct)
    {
        var result = await _service.GetSettlement(id, ct);
        return Success(result);
    }

    [HttpPost("admin/settlements/{id:guid}/approve")]
    [RequirePermission(Permissions.SettlementsApprove)]
    public async Task<ActionResult<ApiResponse<SettlementDto>>> ApproveSettlement(Guid id, [FromBody] ReviewSettlementDto request, CancellationToken ct)
    {
        var result = await _service.ApproveSettlement(id, request, ct);
        return Success(result);
    }

    [HttpPost("admin/settlements/{id:guid}/reject")]
    [RequirePermission(Permissions.SettlementsApprove)]
    public async Task<ActionResult<ApiResponse<SettlementDto>>> RejectSettlement(Guid id, [FromBody] ReviewSettlementDto request, CancellationToken ct)
    {
        var result = await _service.RejectSettlement(id, request, ct);
        return Success(result);
    }

    [HttpPost("admin/settlements/{id:guid}/payment")]
    [RequirePermission(Permissions.SettlementsPay)]
    public async Task<ActionResult<ApiResponse<SettlementDto>>> RecordPayment(Guid id, [FromBody] RecordPaymentDto request, CancellationToken ct)
    {
        var result = await _service.RecordPayment(id, request, ct);
        return Success(result);
    }

    [HttpGet("admin/settlements/{id:guid}/export")]
    [RequirePermission(Permissions.SettlementsView)]
    public async Task<IActionResult> ExportSettlement(Guid id, CancellationToken ct)
    {
        var file = await _service.ExportSettlement(id, ct);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
