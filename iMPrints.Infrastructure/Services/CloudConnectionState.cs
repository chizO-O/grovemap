namespace iMPrints.Infrastructure.Services;

/// <summary>Shared, process-wide view of whether the cloud is reachable.</summary>
public interface ICloudConnectionState
{
    bool PlatformCloudAvailable { get; }
    DateTime LastCheckedUtc { get; }
    void Set(bool available);
}

public class CloudConnectionState : ICloudConnectionState
{
    public bool PlatformCloudAvailable { get; private set; }
    public DateTime LastCheckedUtc { get; private set; }

    public void Set(bool available)
    {
        PlatformCloudAvailable = available;
        LastCheckedUtc = DateTime.UtcNow;
    }
}
