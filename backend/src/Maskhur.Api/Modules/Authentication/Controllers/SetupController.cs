using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Authentication.Dtos;
using Maskhur.Api.Modules.Authentication.Services;

namespace Maskhur.Api.Modules.Authentication.Controllers;

/// <summary>First-run only. Anonymous by design; closes itself once a Super Admin exists.</summary>
public class SetupController : BaseApiController
{
    private readonly SetupService _service;

    public SetupController(SetupService service) => _service = service;

    [HttpGet("setup/status")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<SetupStatusDto>>> Status(CancellationToken ct) =>
        Success(await _service.GetStatus(ct));

    [HttpPost("setup/super-admin/otp/request")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<OtpSentDto>>> RequestOtp([FromBody] SetupOtpRequestDto request, CancellationToken ct) =>
        Success(await _service.RequestOtp(request, ct));

    [HttpPost("setup/super-admin")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<SuperAdminCreatedDto>>> CreateSuperAdmin([FromBody] CreateSuperAdminDto request, CancellationToken ct) =>
        CreatedResult(await _service.CreateSuperAdmin(request, ct));
}
