using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Staff.Dtos;
using Maskhur.Api.Modules.Staff.Services;

namespace Maskhur.Api.Modules.Staff.Controllers;

public class StaffController : BaseApiController
{
    private readonly StaffService _service;

    public StaffController(StaffService service) => _service = service;

    [HttpPost("business/staff")]
    [RequirePermission(Permissions.BusinessStaffCreate)]
    public async Task<ActionResult<ApiResponse<BusinessStaffDto>>> CreateStaff([FromBody] CreateBusinessStaffDto request, CancellationToken ct)
    {
        var result = await _service.CreateStaff(request, ct);
        return CreatedResult(result);
    }

    [HttpGet("business/staff")]
    [RequirePermission(Permissions.BusinessStaffView)]
    public async Task<ActionResult<ApiResponse<PagedResult<BusinessStaffDto>>>> ListStaff([FromQuery] PagedQuery query, CancellationToken ct)
    {
        var result = await _service.ListStaff(query, ct);
        return Success(result);
    }

    [HttpGet("business/staff/{id:guid}")]
    [RequirePermission(Permissions.BusinessStaffView)]
    public async Task<ActionResult<ApiResponse<BusinessStaffDto>>> GetStaff(Guid id, CancellationToken ct)
    {
        var result = await _service.GetStaff(id, ct);
        return Success(result);
    }

    [HttpPut("business/staff/{id:guid}")]
    [RequirePermission(Permissions.BusinessStaffUpdate)]
    public async Task<ActionResult<ApiResponse<BusinessStaffDto>>> UpdateStaff(Guid id, [FromBody] UpdateBusinessStaffDto request, CancellationToken ct)
    {
        var result = await _service.UpdateStaff(id, request, ct);
        return Success(result);
    }

    [HttpPost("business/staff/{id:guid}/branches")]
    [RequirePermission(Permissions.BusinessStaffUpdate)]
    public async Task<IActionResult> AssignBranches(Guid id, [FromBody] AssignBranchesDto request, CancellationToken ct)
    {
        await _service.AssignBranches(id, request, ct);
        return Success();
    }

    [HttpPatch("business/staff/{id:guid}/status")]
    [RequirePermission(Permissions.BusinessStaffUpdate)]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetStatusDto request, CancellationToken ct)
    {
        await _service.SetStatus(id, request, ct);
        return Success();
    }
}
