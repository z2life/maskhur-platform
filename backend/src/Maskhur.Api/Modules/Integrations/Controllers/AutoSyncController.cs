using System.Security.Cryptography;
using System.Text;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Integrations.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Maskhur.Api.Modules.Integrations.Controllers;

/// <summary>
/// Lets an outside timer (for example cron-job.org or UptimeRobot) start the automatic product import. On a free server that sleeps when idle,
/// the built-in timer cannot run while the server sleeps; a call to this address wakes it up and runs what is due. Switched off until AutoSync:Secret is set.
/// </summary>
public class AutoSyncController : BaseApiController
{
    private readonly AutoSyncRunner _runner;
    private readonly IConfiguration _config;

    public AutoSyncController(AutoSyncRunner runner, IConfiguration config)
    {
        _runner = runner; _config = config;
    }

    [HttpPost("integrations/auto-sync/run")]
    [HttpGet("integrations/auto-sync/run")]
    [AllowAnonymous]
    public ActionResult<ApiResponse<object>> Run([FromHeader(Name = "X-Cron-Secret")] string? header, [FromQuery] string? secret)
    {
        var expected = _config["AutoSync:Secret"];
        if (string.IsNullOrWhiteSpace(expected)) return NotFound();
        var sent = !string.IsNullOrEmpty(header) ? header : secret ?? "";
        var a = Encoding.UTF8.GetBytes(expected);
        var b = Encoding.UTF8.GetBytes(sent);
        if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b)) return Unauthorized();
        // Run in the background so the timer gets its answer at once.
        _ = Task.Run(async () => { try { await _runner.RunDueAsync(CancellationToken.None); } catch { } });
        return Success<object>(new { started = true }, "Automatic import started.");
    }
}