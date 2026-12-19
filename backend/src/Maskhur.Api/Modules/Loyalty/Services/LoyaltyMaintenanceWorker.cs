// using Maskhur.Api.Config;
// using Maskhur.Api.Data;
// using Maskhur.Api.Modules.Earning.Services;
// using Maskhur.Api.Modules.Redemptions.Services;
// using Microsoft.EntityFrameworkCore;
// using Microsoft.Extensions.Options;

// namespace Maskhur.Api.Modules.Loyalty.Services;

// /// <summary>
// /// Housekeeping that has to happen without anyone clicking: points whose pending period is over become available,
// /// held redemptions that were never completed give their points back, and old card codes are deleted.
// /// Runs inside the API process. If you run several API instances it is safe (each step re-checks before acting).
// /// </summary>
// public class LoyaltyMaintenanceWorker : BackgroundService
// {
//     private readonly IServiceScopeFactory _scopes;
//     private readonly ILogger<LoyaltyMaintenanceWorker> _log;
//     private readonly LoyaltyRuntimeSettings _settings;

//     public LoyaltyMaintenanceWorker(IServiceScopeFactory scopes, ILogger<LoyaltyMaintenanceWorker> log, IOptions<LoyaltyRuntimeSettings> settings)
//     {
//         _scopes = scopes; _log = log; _settings = settings.Value;
//     }

//     protected override async Task ExecuteAsync(CancellationToken stoppingToken)
//     {
//         var every = TimeSpan.FromMinutes(Math.Max(1, _settings.MaintenanceIntervalMinutes));
//         await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken).ContinueWith(_ => { });
//         while (!stoppingToken.IsCancellationRequested)
//         {
//             try
//             {
//                 using var scope = _scopes.CreateScope();
//                 var released = await scope.ServiceProvider.GetRequiredService<EarningService>().ReleaseDueAsync(stoppingToken);
//                 var expired = await scope.ServiceProvider.GetRequiredService<RedemptionsService>().ExpireHoldsAsync(stoppingToken);
//                 var cutoff = DateTime.UtcNow.AddDays(-1);
//                 await scope.ServiceProvider.GetRequiredService<AppDbContext>().CardTokens.Where(t => t.ExpiresAt < cutoff).ExecuteDeleteAsync(stoppingToken);
//                 if (released + expired > 0) _log.LogInformation("Loyalty maintenance: released {Released} pending batches, expired {Expired} holds.", released, expired);
//             }
//             catch (OperationCanceledException) { break; }
//             catch (Exception e) { _log.LogError(e, "Loyalty maintenance failed; it will try again."); }
//             await Task.Delay(every, stoppingToken).ContinueWith(_ => { });
//         }
//     }
// }

using Maskhur.Api.Config;
using Maskhur.Api.Data;
using Maskhur.Api.Modules.Earning.Services;
using Maskhur.Api.Modules.Redemptions.Services;
using Maskhur.Api.Modules.Rewards.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Maskhur.Api.Modules.Loyalty.Services;

/// <summary>
/// Housekeeping that has to happen without anyone clicking: points whose pending period is over become available,
/// held redemptions that were never completed give their points back, and old card codes are deleted.
/// Runs inside the API process. If you run several API instances it is safe (each step re-checks before acting).
/// </summary>
public class LoyaltyMaintenanceWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<LoyaltyMaintenanceWorker> _log;
    private readonly LoyaltyRuntimeSettings _settings;

    public LoyaltyMaintenanceWorker(IServiceScopeFactory scopes, ILogger<LoyaltyMaintenanceWorker> log, IOptions<LoyaltyRuntimeSettings> settings)
    {
        _scopes = scopes; _log = log; _settings = settings.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var every = TimeSpan.FromMinutes(Math.Max(1, _settings.MaintenanceIntervalMinutes));
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken).ContinueWith(_ => { });
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var released = await scope.ServiceProvider.GetRequiredService<EarningService>().ReleaseDueAsync(stoppingToken);
                var expired = await scope.ServiceProvider.GetRequiredService<RedemptionsService>().ExpireHoldsAsync(stoppingToken);
                var coupons = await scope.ServiceProvider.GetRequiredService<CouponService>().ExpireDueAsync(stoppingToken);   // unused reward codes: points go back
                var cutoff = DateTime.UtcNow.AddDays(-1);
                await scope.ServiceProvider.GetRequiredService<AppDbContext>().CardTokens.Where(t => t.ExpiresAt < cutoff).ExecuteDeleteAsync(stoppingToken);
                if (released + expired + coupons > 0) _log.LogInformation("Loyalty maintenance: released {Released} pending batches, expired {Expired} holds, expired {Coupons} unused coupons.", released, expired, coupons);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception e) { _log.LogError(e, "Loyalty maintenance failed; it will try again."); }
            await Task.Delay(every, stoppingToken).ContinueWith(_ => { });
        }
    }
}