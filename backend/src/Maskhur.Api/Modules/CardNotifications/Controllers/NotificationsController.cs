using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.CardNotifications.Dtos;
using Maskhur.Api.Modules.CardNotifications.Services;

namespace Maskhur.Api.Modules.CardNotifications.Controllers;

public class NotificationsController : BaseApiController
{
    private readonly NotificationsService _service;

    public NotificationsController(NotificationsService service) => _service = service;

    [HttpPost("notifications/devices")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<DeviceDto>>> RegisterDevice([FromBody] RegisterDeviceDto request, CancellationToken ct)
    {
        var result = await _service.RegisterDevice(request, ct);
        return CreatedResult(result);
    }

    [HttpDelete("notifications/devices/{id:guid}")]
    [Authorize(Policy = Policies.Member)]
    public async Task<IActionResult> RemoveDevice(Guid id, CancellationToken ct)
    {
        await _service.RemoveDevice(id, ct);
        return Success();
    }

    [HttpGet("me/notifications")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<PagedResult<NotificationDto>>>> ListMyNotifications([FromQuery] PagedQuery query, CancellationToken ct)
    {
        var result = await _service.ListMyNotifications(query, ct);
        return Success(result);
    }

    [HttpPatch("me/notifications/{id:guid}/read")]
    [Authorize(Policy = Policies.Member)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        await _service.MarkRead(id, ct);
        return Success();
    }

    [HttpPost("me/notifications/read-all")]
    [Authorize(Policy = Policies.Member)]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        await _service.MarkAllRead(ct);
        return Success();
    }
}
