using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Support.Dtos;
using Maskhur.Api.Modules.Support.Services;

namespace Maskhur.Api.Modules.Support.Controllers;

public class SupportController : BaseApiController
{
    private readonly SupportService _service;

    public SupportController(SupportService service) => _service = service;

    [HttpPost("contact")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<ContactReceiptDto>>> Contact([FromBody] ContactRequestDto request, CancellationToken ct)
        => CreatedResult(await _service.CreateContactTicket(request, ct));

    [HttpPost("contact/track")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<ContactStatusDto>>> TrackContact([FromBody] ContactTrackDto request, CancellationToken ct)
        => Success(await _service.TrackContactTicket(request, ct));

    [HttpPost("support/tickets")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<TicketDto>>> CreateTicket([FromBody] CreateTicketDto request, CancellationToken ct)
    {
        var result = await _service.CreateTicket(request, ct);
        return CreatedResult(result);
    }

    [HttpGet("support/tickets")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<PagedResult<TicketDto>>>> ListTickets([FromQuery] PagedQuery query, CancellationToken ct)
    {
        var result = await _service.ListTickets(query, ct);
        return Success(result);
    }

    [HttpGet("support/tickets/{id:guid}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<TicketDetailDto>>> GetTicket(Guid id, CancellationToken ct)
    {
        var result = await _service.GetTicket(id, ct);
        return Success(result);
    }

    [HttpPost("support/tickets/{id:guid}/messages")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<TicketMessageDto>>> AddMessage(Guid id, [FromBody] AddTicketMessageDto request, CancellationToken ct)
    {
        var result = await _service.AddMessage(id, request, ct);
        return Success(result);
    }

    [HttpPatch("admin/support/tickets/{id:guid}/status")]
    [RequirePermission(Permissions.SupportManage)]
    public async Task<IActionResult> SetTicketStatus(Guid id, [FromBody] UpdateTicketStatusDto request, CancellationToken ct)
    {
        await _service.SetTicketStatus(id, request, ct);
        return Success();
    }
}
