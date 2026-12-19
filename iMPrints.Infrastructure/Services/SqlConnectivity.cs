using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace iMPrints.Infrastructure.Services;

/// <summary>Short-timeout SQL reachability probe used by the cloud-first router.</summary>
public static class SqlConnectivity
{
    public static async Task<bool> CanConnectAsync(string connectionString, int timeoutSeconds,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(connectionString)) return false;

        try
        {
            var builder = new SqlConnectionStringBuilder(connectionString)
            {
                ConnectTimeout = Math.Max(1, timeoutSeconds)
            };

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, timeoutSeconds) + 1));

            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync(cts.Token);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Appends SQL credentials from configuration when the base string has none.</summary>
    public static string WithCredentials(string connectionString, IConfiguration configuration, string credentialKey)
    {
        if (string.IsNullOrWhiteSpace(connectionString) || string.IsNullOrWhiteSpace(credentialKey))
            return connectionString;

        var csb = new SqlConnectionStringBuilder(connectionString);
        if (!string.IsNullOrWhiteSpace(csb.UserID)) return connectionString;

        var userId = configuration[$"TenantCredentials:{credentialKey}:UserId"];
        var password = configuration[$"TenantCredentials:{credentialKey}:Password"];
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(password))
            return connectionString;

        csb.UserID = userId;
        csb.Password = password;
        return csb.ConnectionString;
    }
}
