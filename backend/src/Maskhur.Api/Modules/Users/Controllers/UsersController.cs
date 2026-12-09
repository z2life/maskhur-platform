using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Users.Dtos;
using Maskhur.Api.Modules.Users.Services;

namespace Maskhur.Api.Modules.Users.Controllers;

public class UsersController : BaseApiController
{
    private readonly UsersService _service;

    public UsersController(UsersService service) => _service = service;

    [HttpPost("admin/users")]
    [RequirePermission(Permissions.UsersCreate)]
    public async Task<ActionResult<ApiResponse<StaffUserDto>>> CreateUser([FromBody] CreateStaffUserDto request, CancellationToken ct)
    {
        var result = await _service.CreateUser(request, ct);
        return CreatedResult(result);
    }

    [HttpGet("admin/users")]
    [RequirePermission(Permissions.UsersView)]
    public async Task<ActionResult<ApiResponse<PagedResult<StaffUserDto>>>> ListUsers([FromQuery] PagedQuery query, CancellationToken ct)
    {
        var result = await _service.ListUsers(query, ct);
        return Success(result);
    }

    [HttpGet("admin/users/{id:guid}")]
    [RequirePermission(Permissions.UsersView)]
    public async Task<ActionResult<ApiResponse<StaffUserDto>>> GetUser(Guid id, CancellationToken ct)
    {
        var result = await _service.GetUser(id, ct);
        return Success(result);
    }

    [HttpPut("admin/users/{id:guid}")]
    [RequirePermission(Permissions.UsersUpdate)]
    public async Task<ActionResult<ApiResponse<StaffUserDto>>> UpdateUser(Guid id, [FromBody] UpdateStaffUserDto request, CancellationToken ct)
    {
        var result = await _service.UpdateUser(id, request, ct);
        return Success(result);
    }

    [HttpPatch("admin/users/{id:guid}/status")]
    [RequirePermission(Permissions.UsersStatus)]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetStatusDto request, CancellationToken ct)
    {
        await _service.SetStatus(id, request, ct);
        return Success();
    }

    [HttpPost("admin/users/{id:guid}/reset-password")]
    [RequirePermission(Permissions.UsersResetPassword)]
    public async Task<ActionResult<ApiResponse<ResetPasswordResultDto>>> ResetPassword(Guid id, [FromBody] ResetPasswordDto request, CancellationToken ct)
    {
        var result = await _service.ResetPassword(id, request, ct);
        return Success(result);
    }

    [HttpGet("admin/users/{id:guid}/roles")]
    [RequirePermission(Permissions.UsersView)]
    public async Task<ActionResult<ApiResponse<List<UserRoleDto>>>> GetRoles(Guid id, CancellationToken ct)
    {
        var result = await _service.GetRoles(id, ct);
        return Success(result);
    }
}
