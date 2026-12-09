using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Audit.Dtos;
using Maskhur.Api.Modules.Audit.Services;

namespace Maskhur.Api.Modules.Audit.Controllers;

public class AuditController : BaseApiController
{
    private readonly AuditService _service;

    public AuditController(AuditService service) => _service = service;

    [HttpGet("admin/audit-logs")]
    [RequirePermission(Permissions.AuditView)]
    public async Task<ActionResult<ApiResponse<PagedResult<AuditLogDto>>>> ListAuditLogs([FromQuery] AuditQuery query, CancellationToken ct)
    {
        var result = await _service.ListAuditLogs(query, ct);
        return Success(result);
    }

    [HttpGet("admin/audit-logs/{id:guid}")]
    [RequirePermission(Permissions.AuditView)]
    public async Task<ActionResult<ApiResponse<AuditLogDto>>> GetAuditLog(Guid id, CancellationToken ct)
    {
        var result = await _service.GetAuditLog(id, ct);
        return Success(result);
    }
}
