using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Authentication.Dtos;
using Maskhur.Api.Modules.Authentication.Services;

namespace Maskhur.Api.Modules.Authentication.Controllers;

public class StaffAuthController : BaseApiController
{
    private readonly StaffAuthService _service;

    public StaffAuthController(StaffAuthService service) => _service = service;

    [HttpPost("staff/auth/login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<StaffLoginResultDto>>> Login([FromBody] StaffLoginDto request, CancellationToken ct)
    {
        var result = await _service.Login(request, ct);
        return Success(result);
    }

    [HttpPost("staff/auth/mfa/verify")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<AuthTokenDto>>> VerifyMfa([FromBody] StaffMfaVerifyDto request, CancellationToken ct)
    {
        var result = await _service.VerifyMfa(request, ct);
        return Success(result);
    }

    [HttpPost("staff/auth/token/refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AuthTokenDto>>> RefreshToken([FromBody] RefreshTokenDto request, CancellationToken ct)
    {
        var result = await _service.RefreshToken(request, ct);
        return Success(result);
    }

    [HttpPost("staff/auth/logout")]
    [Authorize(Policy = Policies.Staff)]
    public async Task<IActionResult> Logout([FromBody] LogoutDto request, CancellationToken ct)
    {
        await _service.Logout(request, ct);
        return Success();
    }
}
