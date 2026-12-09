using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Authentication.Dtos;
using Maskhur.Api.Modules.Authentication.Services;

namespace Maskhur.Api.Modules.Authentication.Controllers;

public class AuthController : BaseApiController
{
    private readonly AuthService _service;

    public AuthController(AuthService service) => _service = service;

    [HttpPost("auth/otp/request")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<OtpSentDto>>> RequestOtp([FromBody] OtpRequestDto request, CancellationToken ct)
    {
        var result = await _service.RequestOtp(request, ct);
        return Success(result);
    }

    [HttpPost("auth/otp/verify")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<AuthTokenDto>>> VerifyOtp([FromBody] VerifyOtpDto request, CancellationToken ct)
    {
        var result = await _service.VerifyOtp(request, ct);
        return Success(result);
    }

    [HttpPost("auth/token/refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AuthTokenDto>>> RefreshToken([FromBody] RefreshTokenDto request, CancellationToken ct)
    {
        var result = await _service.RefreshToken(request, ct);
        return Success(result);
    }

    [HttpPost("auth/logout")]
    [Authorize(Policy = Policies.Member)]
    public async Task<IActionResult> Logout([FromBody] LogoutDto request, CancellationToken ct)
    {
        await _service.Logout(request, ct);
        return Success();
    }

    [HttpPost("auth/otp/resend")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<OtpSentDto>>> ResendOtp([FromBody] OtpRequestDto request, CancellationToken ct)
    {
        var result = await _service.ResendOtp(request, ct);
        return Success(result);
    }
}
