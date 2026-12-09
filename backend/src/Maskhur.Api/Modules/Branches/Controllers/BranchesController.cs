using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Branches.Dtos;
using Maskhur.Api.Modules.Branches.Services;

namespace Maskhur.Api.Modules.Branches.Controllers;

public class BranchesController : BaseApiController
{
    private readonly BranchesService _service;

    public BranchesController(BranchesService service) => _service = service;

    [HttpPost("admin/businesses/{businessId:guid}/branches")]
    [RequirePermission(Permissions.BranchesCreate)]
    public async Task<ActionResult<ApiResponse<BranchDto>>> CreateBranch(Guid businessId, [FromBody] CreateBranchDto request, CancellationToken ct)
    {
        var result = await _service.CreateBranch(businessId, request, ct);
        return CreatedResult(result);
    }

    [HttpGet("businesses/{businessId:guid}/branches")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<List<BranchDto>>>> ListBranches(Guid businessId, CancellationToken ct)
    {
        var result = await _service.ListBranches(businessId, ct);
        return Success(result);
    }

    [HttpGet("branches/{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<BranchDto>>> GetBranch(Guid id, CancellationToken ct)
    {
        var result = await _service.GetBranch(id, ct);
        return Success(result);
    }

    [HttpPut("admin/branches/{id:guid}")]
    [RequirePermission(Permissions.BranchesUpdate)]
    public async Task<ActionResult<ApiResponse<BranchDto>>> UpdateBranch(Guid id, [FromBody] UpdateBranchDto request, CancellationToken ct)
    {
        var result = await _service.UpdateBranch(id, request, ct);
        return Success(result);
    }

    [HttpPatch("admin/branches/{id:guid}/status")]
    [RequirePermission(Permissions.BranchesStatus)]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetStatusDto request, CancellationToken ct)
    {
        await _service.SetStatus(id, request, ct);
        return Success();
    }
}
