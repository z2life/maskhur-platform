// using Maskhur.Api.Common;
// using Microsoft.EntityFrameworkCore;

// namespace Maskhur.Api.Middleware;

// public class ExceptionMiddleware
// {
//     private readonly RequestDelegate _next;
//     private readonly ILogger<ExceptionMiddleware> _logger;
//     private readonly IHostEnvironment _env;

//     public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, IHostEnvironment env)
//     {
//         _next = next;
//         _logger = logger;
//         _env = env;
//     }

//     public async Task InvokeAsync(HttpContext context)
//     {
//         try
//         {
//             await _next(context);
//         }
//         catch (AppException ex)
//         {
//             await Write(context, ex.StatusCode, ex.Message);
//         }
//         catch (DbUpdateConcurrencyException)
//         {
//             await Write(context, 409, "The record was modified by another request. Please retry.");
//         }
//         catch (Exception ex)
//         {
//             _logger.LogError(ex, "Unhandled exception for {Path}", context.Request.Path);
//             // In development show the real cause (for example a missing table) so it can be fixed quickly.
//             var detail = _env.IsDevelopment() ? $" [{ex.GetBaseException().GetType().Name}: {ex.GetBaseException().Message}]" : string.Empty;
//             await Write(context, 500, "An unexpected error occurred." + detail);
//         }
//     }

//     private static Task Write(HttpContext context, int status, string message)
//     {
//         if (context.Response.HasStarted) return Task.CompletedTask;
//         context.Response.StatusCode = status;
//         var body = ApiResponse<object>.Fail(message);
//         body.TraceId = context.TraceIdentifier;
//         return context.Response.WriteAsJsonAsync(body);
//     }
// }
using Maskhur.Api.Common;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Middleware;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (AppException ex)
        {
            await Write(context, ex.StatusCode, ex.Message);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The caller closed the connection (the app moved on, lost signal, or the page was closed). Nobody is waiting for an answer: not an error.
            _logger.LogDebug("Request cancelled by the caller: {Path}", context.Request.Path);
            if (!context.Response.HasStarted) context.Response.StatusCode = 499;
        }
        catch (DbUpdateConcurrencyException)
        {
            await Write(context, 409, "The record was modified by another request. Please retry.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception for {Path}", context.Request.Path);
            // In development show the real cause (for example a missing table) so it can be fixed quickly.
            var detail = _env.IsDevelopment() ? $" [{ex.GetBaseException().GetType().Name}: {ex.GetBaseException().Message}]" : string.Empty;
            await Write(context, 500, "An unexpected error occurred." + detail);
        }
    }

    private static Task Write(HttpContext context, int status, string message)
    {
        if (context.Response.HasStarted) return Task.CompletedTask;
        context.Response.StatusCode = status;
        var body = ApiResponse<object>.Fail(message);
        body.TraceId = context.TraceIdentifier;
        return context.Response.WriteAsJsonAsync(body);
    }
}