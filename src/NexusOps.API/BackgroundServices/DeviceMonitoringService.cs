using Microsoft.Extensions.Options;
using NexusOps.Application.Interfaces.Services;

namespace NexusOps.API.BackgroundServices;

public sealed class DeviceMonitoringService
    : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly DeviceMonitoringOptions _options;

    private readonly ILogger<DeviceMonitoringService> _logger;

    public DeviceMonitoringService(
        IServiceScopeFactory scopeFactory,
        IOptions<DeviceMonitoringOptions> options,
        ILogger<DeviceMonitoringService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation(
                "Device monitoring is disabled.");

            return;
        }

        _logger.LogInformation(
            "Device monitoring started. " +
            "Offline timeout: {Timeout}s, " +
            "Check interval: {Interval}s",
            _options.OfflineTimeoutSeconds,
            _options.CheckIntervalSeconds);

        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(
                _options.CheckIntervalSeconds));

        try
        {
            await CheckDevicesAsync(stoppingToken);

            while (await timer.WaitForNextTickAsync(
                stoppingToken))
            {
                await CheckDevicesAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Normal application shutdown.
        }
        finally
        {
            _logger.LogInformation(
                "Device monitoring stopped.");
        }
    }

    private async Task CheckDevicesAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var monitor = scope.ServiceProvider
                .GetRequiredService<IDeviceOfflineMonitor>();

            var cutoffUtc = DateTime.UtcNow
                .AddSeconds(
                    -_options.OfflineTimeoutSeconds);

            var offlineCount =
                await monitor.MarkOfflineDevicesAsync(
                    cutoffUtc,
                    cancellationToken);

            if (offlineCount > 0)
            {
                _logger.LogWarning(
                    "{DeviceCount} device(s) marked as offline.",
                    offlineCount);
            }
            else
            {
                _logger.LogDebug(
                    "Device monitoring check completed. " +
                    "No new offline devices.");
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Device monitoring check failed.");
        }
    }
}
