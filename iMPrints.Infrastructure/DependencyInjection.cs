using iMPrints.Infrastructure.Data;
using iMPrints.Infrastructure.Identity;
using iMPrints.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace iMPrints.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Cloud-first registration. PlatformDbContext is bound per scope to the cloud
    /// connection while reachable, and to the local database while offline.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, bool cloudReachable, bool runWorker = true)
    {
        var endpoints = new CloudEndpoints
        {
            PlatformCloud = configuration.GetConnectionString("PlatformCloud") ?? string.Empty,
            PlatformLocal = configuration.GetConnectionString("PlatformLocal") ?? string.Empty,
            TenantACloud = configuration.GetConnectionString("TenantACloud") ?? string.Empty,
            TenantALocal = configuration.GetConnectionString("TenantALocal") ?? string.Empty,
            CloudFirst = configuration.GetValue("Sync:CloudFirst", true),
            ProbeTimeoutSeconds = configuration.GetValue("Sync:ProbeTimeoutSeconds", 3),
            ProbeCacheSeconds = configuration.GetValue("Sync:ProbeCacheSeconds", 30)
        };
        services.AddSingleton(endpoints);

        var initialState = new CloudConnectionState();
        initialState.Set(endpoints.CloudFirst && cloudReachable);
        services.AddSingleton<ICloudConnectionState>(initialState);

        services.AddDbContext<PlatformDbContext>((sp, options) =>
        {
            var ep = sp.GetRequiredService<CloudEndpoints>();
            var state = sp.GetRequiredService<ICloudConnectionState>();
            var cloud = PlatformStoreAuthority.UsesCloud(ep) && state.PlatformCloudAvailable;
            var connectionString = cloud ? ep.PlatformCloud : ep.PlatformLocal;
            options.UseSqlServer(connectionString);
        });

        services.AddScoped<TenantDbProvider>();
        services.AddSingleton<IPasswordHasher<ApplicationUser>>(new PasswordHasher<ApplicationUser>());

        // Cloud-first tenant routing and offline synchronisation.
        services.AddSingleton<SyncOutboxInterceptor>();
        services.AddScoped<ITenantDatabaseResolver, TenantDatabaseResolver>();
        services.AddScoped<ITenantDbContextFactory, Services.TenantDbContextFactory>();
        services.AddScoped<ISyncService, SyncService>();
        services.AddScoped<IIdentityReplicationService, IdentityReplicationService>();
        if (runWorker) services.AddHostedService<CloudHealthWorker>();

        return services;
    }
}
