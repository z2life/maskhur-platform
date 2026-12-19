using Maskhur.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Integrations.Services;

/// <summary>
/// Imports the products (codes, names, prices, stock) of every connected Odoo and Shopify by itself, so nobody has to press "Import products".
/// Only a connection that was imported once by hand is kept up to date; it is imported again when its last import is older than AutoSync:IntervalMinutes (default 30). One connection failing never stops the others.
/// Needs no Redis: the "last import" time is kept in the database, and only one run happens at a time inside the process.
/// </summary>
public class AutoSyncRunner
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private readonly IServiceScopeFactory _scopes;
    private readonly IConfiguration _config;
    private readonly ILogger<AutoSyncRunner> _log;

    public AutoSyncRunner(IServiceScopeFactory scopes, IConfiguration config, ILogger<AutoSyncRunner> log)
    {
        _scopes = scopes; _config = config; _log = log;
    }

    public bool Enabled => _config.GetValue("AutoSync:Enabled", true);
    public TimeSpan Interval => TimeSpan.FromMinutes(Math.Max(5, _config.GetValue("AutoSync:IntervalMinutes", 30)));

    /// <summary>Imports every connection that is due. Returns how many were imported. A run that is already going makes this one do nothing.</summary>
    public async Task<int> RunDueAsync(CancellationToken ct)
    {
        if (!await Gate.WaitAsync(0, ct)) return 0;
        try
        {
            var cutoff = DateTime.UtcNow - TimeSpan.FromTicks((long)(Interval.Ticks * 0.9));
            List<Guid> due;
            using (var scope = _scopes.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                due = await db.PosIntegrations.AsNoTracking()
                    .Where(i => i.IsActive && !i.AutoSyncDisabled && i.LastSyncAt != null && i.LastSyncAt <= cutoff)
                    .Select(i => i.Id).ToListAsync(ct);
            }

            var done = 0;
            foreach (var id in due)
            {
                // A fresh scope per connection: a failure in one leaves nothing half-saved for the next.
                using var scope = _scopes.CreateScope();
                try
                {
                    await scope.ServiceProvider.GetRequiredService<IntegrationsService>().SyncProducts(id, ct, automatic: true);
                    done++;
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception e)
                {
                    _log.LogWarning("Automatic product import failed for connection {Id}: {Message}", id, e.Message);
                    var msg = ("Automatic import failed: " + e.Message);
                    if (msg.Length > 900) msg = msg[..900];
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    db.ChangeTracker.Clear();
                    // Remember the attempt, so a broken connection is retried at the next interval and not every minute.
                    await db.PosIntegrations.Where(x => x.Id == id)
                        .ExecuteUpdateAsync(u => u.SetProperty(x => x.LastSyncAt, DateTime.UtcNow).SetProperty(x => x.LastSyncMessage, msg), ct);
                }
            }
            if (done > 0) _log.LogInformation("Automatic product import: {Done} of {Due} connection(s) imported.", done, due.Count);
            return done;
        }
        finally { Gate.Release(); }
    }
}

/// <summary>Checks every minute whether a connection is due. Runs inside the API process.</summary>
public class AutoSyncWorker : BackgroundService
{
    private readonly AutoSyncRunner _runner;
    private readonly ILogger<AutoSyncWorker> _log;

    public AutoSyncWorker(AutoSyncRunner runner, ILogger<AutoSyncWorker> log)
    {
        _runner = runner; _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(90), stoppingToken).ContinueWith(_ => { });
        while (!stoppingToken.IsCancellationRequested)
        {
            try { if (_runner.Enabled) await _runner.RunDueAsync(stoppingToken); }
            catch (OperationCanceledException) { break; }
            catch (Exception e) { _log.LogError(e, "Automatic product import crashed; it will try again."); }
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken).ContinueWith(_ => { });
        }
    }
}