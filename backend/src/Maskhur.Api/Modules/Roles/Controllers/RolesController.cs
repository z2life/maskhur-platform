using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Roles.Dtos;
using Maskhur.Api.Modules.Roles.Services;

namespace Maskhur.Api.Modules.Roles.Controllers;

public class RolesController : BaseApiController
{
    private readonly RolesService _service;

    public RolesController(RolesService service) => _service = service;

    [HttpPost("admin/roles")]
    [RequirePermission(Permissions.RolesCreate)]
    public async Task<ActionResult<ApiResponse<RoleDto>>> CreateRole([FromBody] CreateRoleDto request, CancellationToken ct)
    {
        var result = await _service.CreateRole(request, ct);
        return CreatedResult(result);
    }

    [HttpGet("admin/roles")]
    [RequirePermission(Permissions.RolesView)]
    public async Task<ActionResult<ApiResponse<PagedResult<RoleDto>>>> ListRoles([FromQuery] PagedQuery query, CancellationToken ct)
    {
        var result = await _service.ListRoles(query, ct);
        return Success(result);
    }

    [HttpPut("admin/roles/{id:guid}")]
    [RequirePermission(Permissions.RolesUpdate)]
    public async Task<ActionResult<ApiResponse<RoleDto>>> UpdateRole(Guid id, [FromBody] UpdateRoleDto request, CancellationToken ct)
    {
        var result = await _service.UpdateRole(id, request, ct);
        return Success(result);
    }

    [HttpDelete("admin/roles/{id:guid}")]
    [RequirePermission(Permissions.RolesDelete)]
    public async Task<IActionResult> DeleteRole(Guid id, CancellationToken ct)
    {
        await _service.DeleteRole(id, ct);
        return Success();
    }

    [HttpGet("admin/permissions")]
    [RequirePermission(Permissions.RolesView)]
    public async Task<ActionResult<ApiResponse<List<PermissionDto>>>> ListPermissions(CancellationToken ct)
    {
        var result = await _service.ListPermissions(ct);
        return Success(result);
    }

    [HttpPost("admin/roles/{id:guid}/permissions")]
    [RequirePermission(Permissions.RolesAssign)]
    public async Task<IActionResult> AssignPermissions(Guid id, [FromBody] AssignPermissionsDto request, CancellationToken ct)
    {
        await _service.AssignPermissions(id, request, ct);
        return Success();
    }

    [HttpGet("admin/roles/{id:guid}/permissions")]
    [RequirePermission(Permissions.RolesView)]
    public async Task<ActionResult<ApiResponse<List<PermissionDto>>>> GetRolePermissions(Guid id, CancellationToken ct)
    {
        var result = await _service.GetRolePermissions(id, ct);
        return Success(result);
    }

    [HttpPost("admin/users/{id:guid}/roles")]
    [RequirePermission(Permissions.RolesAssign)]
    public async Task<IActionResult> AssignRoleToUser(Guid id, [FromBody] AssignUserRoleDto request, CancellationToken ct)
    {
        await _service.AssignRoleToUser(id, request, ct);
        return Success();
    }

    [HttpDelete("admin/users/{id:guid}/roles/{roleId:guid}")]
    [RequirePermission(Permissions.RolesAssign)]
    public async Task<IActionResult> RemoveRoleFromUser(Guid id, Guid roleId, CancellationToken ct)
    {
        await _service.RemoveRoleFromUser(id, roleId, ct);
        return Success();
    }
}
