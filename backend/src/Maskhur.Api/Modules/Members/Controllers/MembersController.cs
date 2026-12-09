using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Members.Dtos;
using Maskhur.Api.Modules.Members.Services;

namespace Maskhur.Api.Modules.Members.Controllers;

public class MembersController : BaseApiController
{
    private readonly MembersService _service;

    public MembersController(MembersService service) => _service = service;

    [HttpPost("members/register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<RegisterMemberResultDto>>> RegisterMember([FromBody] RegisterMemberDto request, CancellationToken ct)
    {
        var result = await _service.RegisterMember(request, ct);
        return CreatedResult(result);
    }

    [HttpGet("members")]
    [RequirePermission(Permissions.MembersView)]
    public async Task<ActionResult<ApiResponse<PagedResult<MemberDto>>>> ListMembers([FromQuery] PagedQuery query, CancellationToken ct)
    {
        var result = await _service.ListMembers(query, ct);
        return Success(result);
    }

    [HttpGet("members/{id:guid}")]
    [RequirePermission(Permissions.MembersView)]
    public async Task<ActionResult<ApiResponse<MemberDto>>> GetMember(Guid id, CancellationToken ct)
    {
        var result = await _service.GetMember(id, ct);
        return Success(result);
    }

    [HttpGet("me")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<MemberDto>>> GetMyProfile(CancellationToken ct)
    {
        var result = await _service.GetMyProfile(ct);
        return Success(result);
    }

    [HttpPatch("me")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<MemberDto>>> UpdateMyProfile([FromBody] UpdateProfileDto request, CancellationToken ct)
    {
        var result = await _service.UpdateMyProfile(request, ct);
        return Success(result);
    }

    [HttpGet("me/consents")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<List<ConsentDto>>>> GetMyConsents(CancellationToken ct)
    {
        var result = await _service.GetMyConsents(ct);
        return Success(result);
    }

    [HttpPost("me/consents")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<ConsentDto>>> RecordConsent([FromBody] RecordConsentDto request, CancellationToken ct)
    {
        var result = await _service.RecordConsent(request, ct);
        return Success(result);
    }

    [HttpPost("me/account-deletion-requests")]
    [Authorize(Policy = Policies.Member)]
    public async Task<ActionResult<ApiResponse<AccountDeletionResultDto>>> RequestAccountDeletion([FromBody] AccountDeletionRequestDto request, CancellationToken ct)
    {
        var result = await _service.RequestAccountDeletion(request, ct);
        return Success(result);
    }

    [HttpPatch("admin/members/{id:guid}/status")]
    [RequirePermission(Permissions.MembersStatus)]
    public async Task<IActionResult> SetMemberStatus(Guid id, [FromBody] MemberStatusDto request, CancellationToken ct)
    {
        await _service.SetMemberStatus(id, request, ct);
        return Success();
    }
}
