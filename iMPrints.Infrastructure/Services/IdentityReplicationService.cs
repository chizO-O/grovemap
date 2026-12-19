using iMPrints.Infrastructure.Data;
using iMPrints.Domain.Entities;
using iMPrints.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace iMPrints.Infrastructure.Services;

public class IdentityReplicationResult
{
    public bool CloudAvailable { get; set; }
    public int TenantsProcessed { get; set; }
    public int PlatformUsers { get; set; }
    public int TenantUsers { get; set; }
    public int NewRoles { get; set; }
    public List<string> Notes { get; set; } = new();
}

public class OfflineReadiness
{
    public bool CloudAvailable { get; set; }
    public bool LocalPlatformReady { get; set; }
    public bool LocalTenantReady { get; set; }
    public string CheckedTenant { get; set; } = string.Empty;
    public int PlatformUsers { get; set; }
    public int PlatformRoles { get; set; }
    public int Tenants { get; set; }
    public int TenantUsers { get; set; }
    public int TenantRoles { get; set; }
    public int TenantCustomers { get; set; }
    public List<string> Issues { get; set; } = new();
}

public interface IIdentityReplicationService
{
    /// <summary>Replicates the platform (Super Admin) identities to LocalDB.</summary>
    Task<IdentityReplicationResult> ReplicatePlatformAsync(CancellationToken ct = default);

    /// <summary>Replicates one tenant's identities to LocalDB.</summary>
    Task<IdentityReplicationResult> ReplicateTenantAsync(string tenantCode, CancellationToken ct = default);

    /// <summary>Replicates platform and every tenant while the cloud is reachable.</summary>
    Task<IdentityReplicationResult> ReplicateAllAsync(CancellationToken ct = default);

    /// <summary>Verifies the LocalDB fallback can serve an offline login and dashboard.</summary>
    Task<OfflineReadiness> CheckOfflineReadinessAsync(string tenantCode, CancellationToken ct = default);
}

/// <summary>
/// Keeps the LocalDB fallback identities in step with the cloud so a fresh install can
/// still authenticate while offline. Passwords are copied as Identity hashes, never clear text.
/// </summary>
public class IdentityReplicationService : IIdentityReplicationService
{
    private readonly CloudEndpoints _endpoints;
    private readonly ICloudConnectionState _state;
    private readonly ITenantDatabaseResolver _resolver;
    private readonly ILogger<IdentityReplicationService> _logger;

    public IdentityReplicationService(CloudEndpoints endpoints, ICloudConnectionState state,
        ITenantDatabaseResolver resolver, ILogger<IdentityReplicationService> logger)
    {
        _endpoints = endpoints;
        _state = state;
        _resolver = resolver;
        _logger = logger;
    }

    public async Task<IdentityReplicationResult> ReplicatePlatformAsync(CancellationToken ct = default)
    {
        var result = new IdentityReplicationResult();

        if (!_state.PlatformCloudAvailable)
        {
            result.Notes.Add("Cloud is unreachable; local identities were left unchanged.");
            return result;
        }

        if (string.IsNullOrWhiteSpace(_endpoints.PlatformCloud) ||
            string.IsNullOrWhiteSpace(_endpoints.PlatformLocal))
        {
            result.Notes.Add("Platform cloud/local connection strings are not configured.");
            return result;
        }

        result.CloudAvailable = await SqlConnectivity.CanConnectAsync(
            _endpoints.PlatformCloud, _endpoints.ProbeTimeoutSeconds, ct);
        if (!result.CloudAvailable)
        {
            result.Notes.Add("Platform cloud is unreachable; local identities were left unchanged.");
            return result;
        }

        await using var cloud = new PlatformDbContext(Options<PlatformDbContext>(_endpoints.PlatformCloud));
        await using var local = new PlatformDbContext(Options<PlatformDbContext>(_endpoints.PlatformLocal));

        var copied = await CopyIdentityAsync(cloud, local, ct);
        result.PlatformUsers = copied.Users;
        result.NewRoles = copied.NewRoles;
        return result;
    }

    public async Task<IdentityReplicationResult> ReplicateTenantAsync(string tenantCode,
        CancellationToken ct = default)
    {
        var result = new IdentityReplicationResult();
        if (string.IsNullOrWhiteSpace(tenantCode)) return result;

        if (!_state.PlatformCloudAvailable)
        {
            result.Notes.Add("Cloud is unreachable; local identities were left unchanged.");
            return result;
        }

        var info = await _resolver.GetDatabaseInfoAsync(tenantCode, ct);
        if (string.IsNullOrWhiteSpace(info.CloudConnectionString) ||
            string.IsNullOrWhiteSpace(info.LocalConnectionString))
        {
            result.Notes.Add($"Tenant '{tenantCode}' has no cloud/local connection-string pair.");
            return result;
        }

        result.CloudAvailable = await SqlConnectivity.CanConnectAsync(
            info.CloudConnectionString, _endpoints.ProbeTimeoutSeconds, ct);
        if (!result.CloudAvailable)
        {
            result.Notes.Add($"Cloud for tenant '{tenantCode}' is unreachable; local identities were left unchanged.");
            return result;
        }

        await using var cloud = new TenantDbContext(Options<TenantDbContext>(info.CloudConnectionString))
        {
            TenantCode = tenantCode
        };
        await using var local = new TenantDbContext(Options<TenantDbContext>(info.LocalConnectionString))
        {
            TenantCode = tenantCode
        };

        var copied = await CopyIdentityAsync(cloud, local, ct);
        result.TenantUsers = copied.Users;
        result.NewRoles = copied.NewRoles;
        result.TenantsProcessed = 1;
        return result;
    }

    public async Task<IdentityReplicationResult> ReplicateAllAsync(CancellationToken ct = default)
    {
        var result = await ReplicatePlatformAsync(ct);

        if (!result.CloudAvailable)
            return result;

        try
        {
            await using var platform = new PlatformDbContext(
                Options<PlatformDbContext>(_endpoints.PlatformCloud));
            var tenantCodes = await platform.Tenants.AsNoTracking()
                .Select(t => t.Code)
                .ToListAsync(ct);

            foreach (var code in tenantCodes)
            {
                var tenant = await ReplicateTenantAsync(code, ct);
                result.TenantUsers += tenant.TenantUsers;
                result.NewRoles += tenant.NewRoles;
                result.TenantsProcessed += tenant.TenantsProcessed;
                result.Notes.AddRange(tenant.Notes);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Tenant identity replication failed.");
            result.Notes.Add("One or more tenant identities could not be replicated: " + ex.Message);
        }

        return result;
    }

    public async Task<OfflineReadiness> CheckOfflineReadinessAsync(string tenantCode,
        CancellationToken ct = default)
    {
        var readiness = new OfflineReadiness { CloudAvailable = _state.PlatformCloudAvailable };
        string? discoveredTenant = null;

        if (string.IsNullOrWhiteSpace(_endpoints.PlatformLocal))
        {
            readiness.Issues.Add("PlatformLocal is not configured.");
        }
        else
        {
            try
            {
                await using var local = new PlatformDbContext(
                    Options<PlatformDbContext>(_endpoints.PlatformLocal));
                if (!await local.Database.CanConnectAsync(ct))
                {
                    readiness.Issues.Add("The local platform database cannot be reached.");
                }
                else
                {
                    var pending = await local.Database.GetPendingMigrationsAsync(ct);
                    if (pending.Any())
                        readiness.Issues.Add("The local platform database has pending migrations.");

                    readiness.PlatformUsers = await local.Users.CountAsync(ct);
                    readiness.PlatformRoles = await local.Roles.CountAsync(ct);
                    readiness.Tenants = await local.Tenants.CountAsync(ct);
                    discoveredTenant = await local.Tenants
                        .OrderBy(t => t.Id)
                        .Select(t => t.Code)
                        .FirstOrDefaultAsync(ct);

                    if (readiness.PlatformUsers == 0)
                        readiness.Issues.Add("No platform users exist locally; offline Super Admin login would fail.");
                    if (readiness.PlatformRoles == 0)
                        readiness.Issues.Add("No platform roles exist locally.");
                    if (readiness.Tenants == 0)
                        readiness.Issues.Add("No tenants exist locally.");

                    readiness.LocalPlatformReady = readiness.PlatformUsers > 0 &&
                                                   readiness.PlatformRoles > 0 &&
                                                   readiness.Tenants > 0;
                }
            }
            catch (Exception ex)
            {
                readiness.Issues.Add("Local platform check failed: " + ex.Message);
            }
        }

        var effectiveTenant = tenantCode;
        if (string.IsNullOrWhiteSpace(effectiveTenant) || effectiveTenant == "PLATFORM")
            effectiveTenant = discoveredTenant;
        readiness.CheckedTenant = effectiveTenant ?? string.Empty;

        if (string.IsNullOrWhiteSpace(effectiveTenant))
        {
            readiness.Issues.Add("No tenant is available locally, so tenant offline readiness cannot be checked.");
            return readiness;
        }

        try
        {
            var info = await _resolver.GetDatabaseInfoAsync(effectiveTenant, ct);
            if (string.IsNullOrWhiteSpace(info.LocalConnectionString))
            {
                readiness.Issues.Add($"Tenant '{effectiveTenant}' has no local fallback database.");
            }
            else
            {
                await using var local = new TenantDbContext(
                    Options<TenantDbContext>(info.LocalConnectionString))
                {
                    TenantCode = effectiveTenant
                };

                if (!await local.Database.CanConnectAsync(ct))
                {
                    readiness.Issues.Add($"The local database for tenant '{effectiveTenant}' cannot be reached.");
                }
                else
                {
                    var pending = await local.Database.GetPendingMigrationsAsync(ct);
                    if (pending.Any())
                        readiness.Issues.Add($"The local database for tenant '{effectiveTenant}' has pending migrations.");

                    readiness.TenantUsers = await local.Users.CountAsync(ct);
                    readiness.TenantRoles = await local.Roles.CountAsync(ct);
                    readiness.TenantCustomers = await local.Customers.CountAsync(ct);

                    if (readiness.TenantUsers == 0)
                        readiness.Issues.Add("No tenant users exist locally; offline staff login would fail.");
                    if (readiness.TenantRoles == 0)
                        readiness.Issues.Add("No tenant roles exist locally.");
                    if (readiness.TenantCustomers == 0)
                        readiness.Issues.Add("The local tenant database has no customer seed data.");

                    readiness.LocalTenantReady = readiness.TenantUsers > 0 && readiness.TenantRoles > 0;
                }
            }
        }
        catch (Exception ex)
        {
            readiness.Issues.Add("Local tenant check failed: " + ex.Message);
        }

        return readiness;
    }

    /// <summary>Upserts roles, users and role memberships from the cloud into the local database.</summary>
    private static async Task<(int Users, int NewRoles)> CopyIdentityAsync(
        IdentityDbContext<ApplicationUser, IdentityRole<int>, int> cloud,
        IdentityDbContext<ApplicationUser, IdentityRole<int>, int> local,
        CancellationToken ct)
    {
        await using var transaction = await local.Database.BeginTransactionAsync(ct);
        var newRoles = 0;
        // Numeric IDs are database-local. Map branch accounts by the immutable Branch.SyncId.
        var branchMap = new Dictionary<int, int>();
        if (cloud is TenantDbContext sourceTenant && local is TenantDbContext targetTenant)
        {
            var sourceBranches = await sourceTenant.Branches.AsNoTracking().ToListAsync(ct);
            var targetBranches = await targetTenant.Branches.ToListAsync(ct);
            foreach (var branch in sourceBranches)
            {
                if (branch.SyncId == Guid.Empty) throw new InvalidOperationException("Cloud branch has no stable identity.");
                var match = targetBranches.SingleOrDefault(b => b.SyncId == branch.SyncId);
                if (targetBranches.Any(b => b.Code == branch.Code && b.SyncId != branch.SyncId))
                    throw new InvalidOperationException("Cloud/local branch identities conflict. Reconcile the branch records before copying accounts.");
                if (match == null)
                {
                    match = new Branch { SyncId = branch.SyncId, Code = branch.Code };
                    targetTenant.Branches.Add(match);
                    targetBranches.Add(match);
                }
                match.Code = branch.Code;
                match.Name = branch.Name;
                match.Address = branch.Address;
                match.IsActive = branch.IsActive;
                match.UpdatedAt = branch.UpdatedAt;
            }
            await targetTenant.SaveChangesAsync(ct);
            foreach (var branch in sourceBranches)
                branchMap[branch.Id] = targetBranches.Single(b => b.SyncId == branch.SyncId).Id;
        }

        // ---- Roles ----
        var cloudRoles = await cloud.Roles.AsNoTracking().ToListAsync(ct);
        var localRoles = await local.Roles.ToListAsync(ct);
        var roleMap = new Dictionary<int, int>();

        foreach (var cloudRole in cloudRoles)
        {
            var normalized = cloudRole.NormalizedName ?? cloudRole.Name?.ToUpperInvariant();
            var localRole = localRoles.FirstOrDefault(r =>
                string.Equals(r.NormalizedName, normalized, StringComparison.OrdinalIgnoreCase));

            if (localRole == null)
            {
                localRole = new IdentityRole<int>
                {
                    Name = cloudRole.Name,
                    NormalizedName = normalized,
                    ConcurrencyStamp = cloudRole.ConcurrencyStamp ?? Guid.NewGuid().ToString()
                };
                local.Roles.Add(localRole);
                localRoles.Add(localRole);
                newRoles++;
            }

            roleMap[cloudRole.Id] = localRole.Id;
        }

        if (newRoles > 0)
            await local.SaveChangesAsync(ct);

        // ---- Users ----
        var cloudUsers = await cloud.Users.AsNoTracking().ToListAsync(ct);
        var localUsers = await local.Users.ToListAsync(ct);
        var userMap = new Dictionary<int, int>();
        var usersCopied = 0;

        foreach (var cloudUser in cloudUsers)
        {
            var localUser = localUsers.FirstOrDefault(u =>
                string.Equals(u.NormalizedUserName, cloudUser.NormalizedUserName,
                    StringComparison.OrdinalIgnoreCase));

            if (localUser == null)
            {
                localUser = new ApplicationUser
                {
                    UserName = cloudUser.UserName,
                    NormalizedUserName = cloudUser.NormalizedUserName
                };
                local.Users.Add(localUser);
                localUsers.Add(localUser);
            }

            localUser.UserName = cloudUser.UserName;
            localUser.NormalizedUserName = cloudUser.NormalizedUserName;
            localUser.Email = cloudUser.Email;
            localUser.NormalizedEmail = cloudUser.NormalizedEmail;
            localUser.EmailConfirmed = cloudUser.EmailConfirmed;
            localUser.PasswordHash = cloudUser.PasswordHash;
            localUser.SecurityStamp = cloudUser.SecurityStamp;
            localUser.ConcurrencyStamp = cloudUser.ConcurrencyStamp;
            localUser.PhoneNumber = cloudUser.PhoneNumber;
            localUser.PhoneNumberConfirmed = cloudUser.PhoneNumberConfirmed;
            localUser.TwoFactorEnabled = cloudUser.TwoFactorEnabled;
            localUser.LockoutEnd = cloudUser.LockoutEnd;
            localUser.LockoutEnabled = cloudUser.LockoutEnabled;
            localUser.AccessFailedCount = cloudUser.AccessFailedCount;
            localUser.FullName = cloudUser.FullName;
            localUser.IsActive = cloudUser.IsActive;
            localUser.TenantCode = cloudUser.TenantCode;
            if (cloudUser.BranchId.HasValue)
            {
                if (!branchMap.TryGetValue(cloudUser.BranchId.Value, out var mappedBranch))
                    throw new InvalidOperationException("Cannot map an employee's branch safely.");
                localUser.BranchId = mappedBranch;
            }
            else localUser.BranchId = null;
            localUser.JobTitle = cloudUser.JobTitle;
            localUser.LastLoginAt = cloudUser.LastLoginAt;

            userMap[cloudUser.Id] = localUser.Id;
            usersCopied++;
        }

        await local.SaveChangesAsync(ct);

        // Ids are now assigned, so the mapping can be refreshed before wiring roles.
        foreach (var cloudUser in cloudUsers)
        {
            var localUser = localUsers.FirstOrDefault(u =>
                string.Equals(u.NormalizedUserName, cloudUser.NormalizedUserName,
                    StringComparison.OrdinalIgnoreCase));
            if (localUser != null) userMap[cloudUser.Id] = localUser.Id;
        }

        // ---- Role memberships ----
        var cloudMemberships = await cloud.UserRoles.AsNoTracking().ToListAsync(ct);
        var localMemberships = await local.UserRoles.ToListAsync(ct);
        var authoritative = cloudMemberships.Where(m => userMap.ContainsKey(m.UserId) && roleMap.ContainsKey(m.RoleId))
            .Select(m => (UserId: userMap[m.UserId], RoleId: roleMap[m.RoleId])).ToHashSet();
        var syncedUserIds = userMap.Values.ToHashSet();
        var obsolete = localMemberships.Where(m => syncedUserIds.Contains(m.UserId) && !authoritative.Contains((m.UserId, m.RoleId))).ToList();
        local.UserRoles.RemoveRange(obsolete);
        var existing = localMemberships.Except(obsolete).Select(m => (m.UserId, m.RoleId)).ToHashSet();

        foreach (var membership in cloudMemberships)
        {
            if (!userMap.TryGetValue(membership.UserId, out var localUserId)) continue;
            if (!roleMap.TryGetValue(membership.RoleId, out var localRoleId)) continue;
            if (!existing.Add((localUserId, localRoleId))) continue;

            local.UserRoles.Add(new IdentityUserRole<int>
            {
                UserId = localUserId,
                RoleId = localRoleId
            });
        }

        await local.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return (usersCopied, newRoles);
    }

    private static DbContextOptions<TContext> Options<TContext>(string connectionString)
        where TContext : DbContext =>
        new DbContextOptionsBuilder<TContext>()
            .UseSqlServer(connectionString)
            .Options;
}
