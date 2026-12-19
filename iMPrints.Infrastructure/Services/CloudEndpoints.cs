namespace iMPrints.Infrastructure.Services;

/// <summary>Connection strings loaded from appsettings / user secrets. No credentials live in code.</summary>
public class CloudEndpoints
{
    public string PlatformCloud { get; set; } = string.Empty;
    public string PlatformLocal { get; set; } = string.Empty;
    public string TenantACloud { get; set; } = string.Empty;
    public string TenantALocal { get; set; } = string.Empty;
    public bool CloudFirst { get; set; } = true;
    public int ProbeTimeoutSeconds { get; set; } = 3;
    public int ProbeCacheSeconds { get; set; } = 30;
}
