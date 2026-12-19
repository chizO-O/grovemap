using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace iMPrints.Infrastructure.Services;

/// <summary>All platform-owned financial and legal writes use exactly one authoritative store.</summary>
public static class PlatformStoreAuthority
{
    public static bool UsesCloud(CloudEndpoints endpoints) =>
        endpoints.CloudFirst && !string.IsNullOrWhiteSpace(endpoints.PlatformCloud);

    public static bool IsAuthoritative(CloudEndpoints endpoints, string? connectionString)
    {
        if (!UsesCloud(endpoints)) return true;
        if (string.IsNullOrWhiteSpace(connectionString)) return false;
        // Actual service registrations pass the configured connection string. Compare canonical
        // connection strings, not just reachability (tenant connectivity is not platform authority).
        try
        {
            var actual = new SqlConnectionStringBuilder(connectionString);
            var configured = new SqlConnectionStringBuilder(endpoints.PlatformCloud);
            // SqlClient may redact passwords after opening the connection; that must
            // not turn a connected cloud scope into an apparent offline scope.
            if (string.Equals(actual.ConnectionString, configured.ConnectionString, StringComparison.Ordinal)) return true;
            return !string.IsNullOrWhiteSpace(actual.InitialCatalog) &&
                !string.IsNullOrWhiteSpace(configured.InitialCatalog) &&
                string.Equals(actual.DataSource.Trim(), configured.DataSource.Trim(), StringComparison.OrdinalIgnoreCase) &&
                string.Equals(actual.InitialCatalog.Trim(), configured.InitialCatalog.Trim(), StringComparison.OrdinalIgnoreCase) &&
                string.Equals(actual.AttachDBFilename, configured.AttachDBFilename, StringComparison.OrdinalIgnoreCase);
        }
        catch (ArgumentException) { return false; }
    }

    public static string Mode(CloudEndpoints endpoints, string? connectionString) =>
        !UsesCloud(endpoints) ? "Local (authoritative)" :
        IsAuthoritative(endpoints, connectionString) ? "Cloud (authoritative)" : "Offline local copy (read-only)";

    // Cache is segregated by cloud server/database, so a different configured platform
    // cannot reuse a previous platform's policies. No credentials are stored.
    public static string PolicyCacheKey(CloudEndpoints endpoints)
    {
        var sql = new SqlConnectionStringBuilder(endpoints.PlatformCloud);
        if (string.IsNullOrWhiteSpace(sql.DataSource) || string.IsNullOrWhiteSpace(sql.InitialCatalog))
            throw new InvalidOperationException("A named cloud database is required for policy caching.");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            sql.DataSource.Trim().ToUpperInvariant() + "|" + sql.InitialCatalog.Trim().ToUpperInvariant())));
    }
}
