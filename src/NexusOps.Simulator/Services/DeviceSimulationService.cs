using NexusOps.Simulator.Configuration;
using NexusOps.Simulator.Models;

namespace NexusOps.Simulator.Services;

public sealed class DeviceSimulationService
{
    private readonly NexusOpsApiClient _apiClient;
    private readonly TelemetryGenerator _generator;
    private readonly SimulatorOptions _options;

    private readonly List<SimulatedDevice> _devices = new();

    public DeviceSimulationService(
        NexusOpsApiClient apiClient,
        TelemetryGenerator generator,
        SimulatorOptions options)
    {
        _apiClient = apiClient;
        _generator = generator;
        _options = options;
    }

    public async Task RunAsync(
        CancellationToken cancellationToken = default)
    {
        await InitializeDevicesAsync(cancellationToken);

        Console.WriteLine();
        Console.WriteLine("Device simulation started.");
        Console.WriteLine(
            $"Interval: {_options.IntervalSeconds} seconds");
        Console.WriteLine("Press Ctrl+C to stop.");
        Console.WriteLine();

        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(_options.IntervalSeconds));

        await SendTelemetryBatchAsync(cancellationToken);

        while (await timer.WaitForNextTickAsync(
            cancellationToken))
        {
            await SendTelemetryBatchAsync(cancellationToken);
        }
    }

    private async Task InitializeDevicesAsync(
        CancellationToken cancellationToken)
    {
        var definitions = new[]
        {
            new
            {
                Name = "SIM-Temperature-01",
                Type = 1,
                Metric = 1
            },
            new
            {
                Name = "SIM-Pressure-01",
                Type = 2,
                Metric = 2
            },
            new
            {
                Name = "SIM-Energy-01",
                Type = 3,
                Metric = 3
            },
            new
            {
                Name = "SIM-Humidity-01",
                Type = 4,
                Metric = 4
            },
            new
            {
                Name = "SIM-Motion-01",
                Type = 5,
                Metric = 5
            }
        };

        var existingDevices =
            await _apiClient.GetDevicesAsync(
                cancellationToken);

        foreach (var definition in definitions)
        {
            var existingDevice = existingDevices
                .FirstOrDefault(d =>
                    d.Name == definition.Name &&
                    d.Type == definition.Type &&
                    d.Location == "Simulation Factory");

            var device = existingDevice
                ?? await _apiClient.RegisterDeviceAsync(
                    definition.Name,
                    definition.Type,
                    "Simulation Factory",
                    cancellationToken);

            _devices.Add(new SimulatedDevice(
                device.Id,
                device.Name,
                definition.Type,
                definition.Metric,
                device.Location));

            var action = existingDevice is null
                ? "REGISTERED"
                : "REUSED";

            Console.WriteLine(
                $"[{action}] {device.Name} - {device.Id}");
        }
    }

    private async Task SendTelemetryBatchAsync(
        CancellationToken cancellationToken)
    {
        foreach (var device in _devices)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var telemetry = _generator.Generate(device);

                await _apiClient.SendTelemetryAsync(
                    telemetry,
                    cancellationToken);

                Console.WriteLine(
                    $"[{DateTime.Now:HH:mm:ss}] " +
                    $"[SUCCESS] {device.Name,-22} " +
                    $"Value: {telemetry.Value,8:F2}");
            }
            catch (HttpRequestException exception)
            {
                Console.WriteLine(
                    $"[{DateTime.Now:HH:mm:ss}] " +
                    $"[ERROR] {device.Name}: " +
                    exception.Message);
            }
            catch (OperationCanceledException)
                when (!cancellationToken.IsCancellationRequested)
            {
                Console.WriteLine(
                    $"[TIMEOUT] {device.Name}");
            }
        }
    }
}
