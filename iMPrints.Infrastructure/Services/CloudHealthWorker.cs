using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using iMPrints.Infrastructure.Data;
using Microsoft.Extensions.Logging;

namespace iMPrints.Infrastructure.Services;

/// <summary>Periodically refreshes whether the cloud is reachable.</summary>
public class CloudHealthWorker : BackgroundService
{
    private readonly CloudEndpoints _endpoints;
    private readonly ICloudConnectionState _state;
    private readonly ILogger<CloudHealthWorker> _logger;

    public CloudHealthWorker(CloudEndpoints endpoints, ICloudConnectionState state,
        ILogger<CloudHealthWorker> logger)
    {
        _endpoints = endpoints;
        _state = state;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!PlatformStoreAuthority.UsesCloud(_endpoints))
        {
            _state.Set(false);
            return; // Explicit local authority must never silently switch to cloud.
        }
        while (!stoppingToken.IsCancellationRequested)
        {
            var ok = await SqlConnectivity.CanConnectAsync(_endpoints.PlatformCloud,
                _endpoints.ProbeTimeoutSeconds, stoppingToken);

            // A cloud that returned after offline startup may still lack this release's
            // platform schema. Do not route requests there until startup has migrated it.
            if (ok && !_state.PlatformCloudAvailable)
            {
                try
                {
                    await using var platform = new PlatformDbContext(new DbContextOptionsBuilder<PlatformDbContext>()
                        .UseSqlServer(_endpoints.PlatformCloud, sql => sql.CommandTimeout(Math.Max(3, _endpoints.ProbeTimeoutSeconds))).Options);
                    if ((await platform.Database.GetPendingMigrationsAsync(stoppingToken)).Any())
                    {
                        ok = false;
                        _logger.LogWarning("Cloud platform schema requires an update. Restart the API while connected after backing up.");
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    ok = false;
                    _logger.LogWarning(ex, "Could not verify the reconnected platform schema.");
                }
            }
            var changed = ok != _state.PlatformCloudAvailable;
            _state.Set(ok);
            if (changed)
                _logger.LogInformation("Platform cloud availability changed to {Available}.", ok);

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(Math.Max(5, _endpoints.ProbeCacheSeconds)), stoppingToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }
    }
}
