namespace NexusOps.Application.Interfaces.Services;

public interface IDeviceOfflineMonitor
{
    Task<int> MarkOfflineDevicesAsync(
        DateTime cutoffUtc,
        CancellationToken cancellationToken = default);
}
