namespace NexusOps.API.BackgroundServices;

public sealed class DeviceMonitoringOptions
{
    public const string SectionName =
        "DeviceMonitoring";

    public bool Enabled { get; init; }

    public int OfflineTimeoutSeconds { get; init; } = 60;

    public int CheckIntervalSeconds { get; init; } = 10;
}
