namespace iMPrints.Infrastructure.Services;

public class TenantDatabaseInfo
{
    public string TenantCode { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string CloudConnectionString { get; set; } = string.Empty;
    public string LocalConnectionString { get; set; } = string.Empty;
    public string CredentialKey { get; set; } = string.Empty;
    public bool CloudFirst { get; set; } = true;
    public bool SyncEnabled { get; set; } = true;
    public string PreferredMode { get; set; } = "Cloud";
}

public interface ITenantDatabaseResolver
{
    Task<TenantDatabaseInfo> GetDatabaseInfoAsync(string tenantCode, CancellationToken ct = default);
}
