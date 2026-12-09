using Microsoft.AspNetCore.Mvc;

namespace Maskhur.Api.Common;

/// <summary>All controllers live under /api/v1 and return the ApiResponse envelope.</summary>
[ApiController]
[Route("api/v1")]
public abstract class BaseApiController : ControllerBase
{
    protected ActionResult<ApiResponse<T>> Success<T>(T data, string? message = null) =>
        Ok(Stamp(ApiResponse<T>.Ok(data, message)));

    protected ActionResult<ApiResponse<T>> CreatedResult<T>(T data, string? message = null) =>
        StatusCode(StatusCodes.Status201Created, Stamp(ApiResponse<T>.Ok(data, message)));

    protected IActionResult Success(string? message = null) =>
        Ok(Stamp(ApiResponse<object?>.Ok(null, message)));

    private ApiResponse<T> Stamp<T>(ApiResponse<T> r)
    {
        r.TraceId = HttpContext.TraceIdentifier;
        return r;
    }
}
