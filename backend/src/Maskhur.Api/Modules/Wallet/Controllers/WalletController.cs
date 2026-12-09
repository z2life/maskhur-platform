using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Wallet.Dtos;
using Maskhur.Api.Modules.Wallet.Services;

namespace Maskhur.Api.Modules.Wallet.Controllers;

public class WalletController : BaseApiController
{
    private readonly WalletService _service;

    public WalletController(WalletService service) => _service = service;

    [HttpGet("me/wallet")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<WalletDto>>> GetMyWallet(CancellationToken ct)
    {
        var result = await _service.GetMyWallet(ct);
        return Success(result);
    }

    [HttpGet("me/transactions")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<PagedResult<LedgerEntryDto>>>> GetMyTransactions([FromQuery] PagedQuery query, CancellationToken ct)
    {
        var result = await _service.GetMyTransactions(query, ct);
        return Success(result);
    }

    [HttpGet("me/wallet/expiring-points")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<List<ExpiringPointsDto>>>> GetExpiringPoints(CancellationToken ct)
    {
        var result = await _service.GetExpiringPoints(ct);
        return Success(result);
    }

    [HttpGet("admin/members/{id:guid}/wallet")]
    [RequirePermission(Permissions.WalletAdminView)]
    public async Task<ActionResult<ApiResponse<WalletDto>>> GetMemberWallet(Guid id, CancellationToken ct)
    {
        var result = await _service.GetMemberWallet(id, ct);
        return Success(result);
    }

    [HttpGet("admin/members/{id:guid}/ledger")]
    [RequirePermission(Permissions.WalletAdminView)]
    public async Task<ActionResult<ApiResponse<PagedResult<LedgerEntryDto>>>> GetMemberLedger(Guid id, [FromQuery] PagedQuery query, CancellationToken ct)
    {
        var result = await _service.GetMemberLedger(id, query, ct);
        return Success(result);
    }
}
