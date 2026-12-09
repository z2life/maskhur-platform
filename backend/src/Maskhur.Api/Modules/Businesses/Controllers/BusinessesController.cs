using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Businesses.Dtos;
using Maskhur.Api.Modules.Businesses.Services;

namespace Maskhur.Api.Modules.Businesses.Controllers;

public class BusinessesController : BaseApiController
{
    private readonly BusinessesService _service;

    public BusinessesController(BusinessesService service) => _service = service;

    [HttpPost("admin/businesses")]
    [RequirePermission(Permissions.BusinessesCreate)]
    public async Task<ActionResult<ApiResponse<BusinessDto>>> CreateBusiness([FromBody] CreateBusinessDto request, CancellationToken ct)
    {
        var result = await _service.CreateBusiness(request, ct);
        return CreatedResult(result);
    }

    [HttpGet("admin/businesses")]
    [RequirePermission(Permissions.BusinessesView)]
    public async Task<ActionResult<ApiResponse<PagedResult<BusinessDto>>>> ListBusinesses([FromQuery] PagedQuery query, CancellationToken ct)
    {
        var result = await _service.ListBusinesses(query, ct);
        return Success(result);
    }

    [HttpGet("admin/businesses/{id:guid}")]
    [RequirePermission(Permissions.BusinessesView)]
    public async Task<ActionResult<ApiResponse<BusinessDto>>> GetBusiness(Guid id, CancellationToken ct)
    {
        var result = await _service.GetBusiness(id, ct);
        return Success(result);
    }

    [HttpPut("admin/businesses/{id:guid}")]
    [RequirePermission(Permissions.BusinessesUpdate)]
    public async Task<ActionResult<ApiResponse<BusinessDto>>> UpdateBusiness(Guid id, [FromBody] UpdateBusinessDto request, CancellationToken ct)
    {
        var result = await _service.UpdateBusiness(id, request, ct);
        return Success(result);
    }

    [HttpPatch("admin/businesses/{id:guid}/status")]
    [RequirePermission(Permissions.BusinessesStatus)]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetStatusDto request, CancellationToken ct)
    {
        await _service.SetStatus(id, request, ct);
        return Success();
    }

    [HttpGet("businesses")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<PublicBusinessDto>>>> ListPublic([FromQuery] PagedQuery query, CancellationToken ct)
    {
        var result = await _service.ListPublic(query, ct);
        return Success(result);
    }

    [HttpGet("businesses/{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PublicBusinessDto>>> GetPublic(Guid id, CancellationToken ct)
    {
        var result = await _service.GetPublic(id, ct);
        return Success(result);
    }
}
