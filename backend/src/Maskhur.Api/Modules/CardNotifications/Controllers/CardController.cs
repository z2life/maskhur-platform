using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.CardNotifications.Dtos;
using Maskhur.Api.Modules.CardNotifications.Services;

namespace Maskhur.Api.Modules.CardNotifications.Controllers;

public class CardController : BaseApiController
{
    private readonly CardService _service;

    public CardController(CardService service) => _service = service;

    [HttpPost("me/card-token")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<CardTokenDto>>> IssueCardToken(CancellationToken ct)
    {
        var result = await _service.IssueCardToken(ct);
        return Success(result);
    }

    [HttpGet("me/card")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<CardDto>>> GetCard(CancellationToken ct)
    {
        var result = await _service.GetCard(ct);
        return Success(result);
    }
}
