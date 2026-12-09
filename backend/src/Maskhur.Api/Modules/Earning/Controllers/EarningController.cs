using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Earning.Dtos;
using Maskhur.Api.Modules.Earning.Services;

namespace Maskhur.Api.Modules.Earning.Controllers;

public class EarningController : BaseApiController
{
    private readonly EarningService _service;

    public EarningController(EarningService service) => _service = service;

    [HttpPost("pos/members/lookup")]
    [RequirePermission(Permissions.PosLookup)]
    public async Task<ActionResult<ApiResponse<MemberLookupResultDto>>> LookupMember([FromBody] MemberLookupDto request, CancellationToken ct)
    {
        var result = await _service.LookupMember(request, ct);
        return Success(result);
    }

    [HttpPost("pos/transactions")]
    [RequirePermission(Permissions.PosTransactionsCreate)]
    public async Task<ActionResult<ApiResponse<PosTransactionDto>>> SubmitTransaction([FromBody] SubmitSaleDto request, [FromHeader(Name = "Idempotency-Key")] string idempotencyKey, CancellationToken ct)
    {
        var result = await _service.SubmitTransaction(request, idempotencyKey, ct);
        return CreatedResult(result);
    }

    [HttpGet("pos/transactions/{id:guid}")]
    [RequirePermission(Permissions.PosTransactionsView)]
    public async Task<ActionResult<ApiResponse<PosTransactionDto>>> GetTransaction(Guid id, CancellationToken ct)
    {
        var result = await _service.GetTransaction(id, ct);
        return Success(result);
    }

    [HttpGet("pos/transactions/by-receipt/{receipt}")]
    [RequirePermission(Permissions.PosTransactionsView)]
    public async Task<ActionResult<ApiResponse<PosTransactionDto>>> GetByReceipt(string receipt, CancellationToken ct)
        => Success(await _service.GetByReceipt(receipt, ct));

    [HttpGet("business/transactions")]
    [RequirePermission(Permissions.BusinessTransactionsView)]
    public async Task<ActionResult<ApiResponse<PagedResult<PosTransactionDto>>>> ListBusinessTransactions([FromQuery] PagedQuery query, CancellationToken ct)
    {
        var result = await _service.ListBusinessTransactions(query, ct);
        return Success(result);
    }

    [HttpPost("admin/points/pending/{id:guid}/release")]
    [RequirePermission(Permissions.PointsRelease)]
    public async Task<ActionResult<ApiResponse<ReleasePendingResultDto>>> ReleasePending(Guid id, CancellationToken ct)
    {
        var result = await _service.ReleasePending(id, ct);
        return Success(result);
    }
}
