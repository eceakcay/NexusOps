using System.Text.Json;
using NexusOps.Simulator.Models;
using NexusOps.Simulator.Services;

namespace NexusOps.Simulator.Communication.Tcp;

public sealed class TcpSimulationService
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly TcpDeviceClient _tcpClient;
    private readonly NexusOpsApiClient _apiClient;
    private readonly TelemetryGenerator _generator;

    public TcpSimulationService(
        TcpDeviceClient tcpClient,
        NexusOpsApiClient apiClient,
        TelemetryGenerator generator)
    {
        _tcpClient = tcpClient;
        _apiClient = apiClient;
        _generator = generator;
    }

    public async Task RunAsync(
        string host,
        int port,
        CancellationToken cancellationToken = default)
    {
        await _tcpClient.ConnectAsync(
            host,
            port,
            cancellationToken);

        var pong = await _tcpClient.SendRawAsync(
            "PING",
            cancellationToken);

        Console.WriteLine($"[PING] {pong}");

        if (pong != "PONG")
        {
            throw new InvalidOperationException(
                "TCP handshake failed.");
        }

        var device = await InitializeDeviceAsync(
            cancellationToken);

        var heartbeat = await _tcpClient.SendAsync(
            "heartbeat",
            new { deviceId = device.Id },
            cancellationToken);

        Console.WriteLine(
            $"[HEARTBEAT] {heartbeat.Message}");

        if (!heartbeat.Success)
        {
            throw new InvalidOperationException(
                heartbeat.Message);
        }

        Console.WriteLine();
        Console.WriteLine("TCP simulation started.");
        Console.WriteLine("Press Ctrl+C to stop.");

        using var timer =
            new PeriodicTimer(TimeSpan.FromSeconds(5));

        await SendTelemetryAsync(
            device,
            cancellationToken);

        while (await timer.WaitForNextTickAsync(
            cancellationToken))
        {
            await SendTelemetryAsync(
                device,
                cancellationToken);
        }
    }

    private async Task<SimulatedDevice> InitializeDeviceAsync(
        CancellationToken cancellationToken)
    {
        const string name = "TCP-Temperature-01";
        const string location = "TCP Simulation Factory";

        var devices = await _apiClient.GetDevicesAsync(
            cancellationToken);

        var existingDevice = devices.FirstOrDefault(
            device =>
                device.Name == name &&
                device.Type == 1 &&
                device.Location == location);

        if (existingDevice is not null)
        {
            Console.WriteLine(
                $"[REUSED] {existingDevice.Name}");

            return new SimulatedDevice(
                existingDevice.Id,
                existingDevice.Name,
                1,
                1,
                existingDevice.Location);
        }

        var response = await _tcpClient.SendAsync(
            "register",
            new
            {
                name,
                type = 1,
                location
            },
            cancellationToken);

        if (!response.Success ||
            response.Data is null)
        {
            throw new InvalidOperationException(
                response.Message);
        }

        var deviceResponse = response.Data.Value
            .Deserialize<DeviceResponse>(JsonOptions)
            ?? throw new InvalidOperationException(
                "Invalid device response.");

        Console.WriteLine(
            $"[REGISTERED] {deviceResponse.Name}");

        Console.WriteLine(
            $"Device ID: {deviceResponse.Id}");

        return new SimulatedDevice(
            deviceResponse.Id,
            deviceResponse.Name,
            1,
            1,
            deviceResponse.Location);
    }

    private async Task SendTelemetryAsync(
        SimulatedDevice device,
        CancellationToken cancellationToken)
    {
        var telemetry = _generator.Generate(device);

        var response = await _tcpClient.SendAsync(
            "telemetry",
            telemetry,
            cancellationToken);

        var status = response.Success
            ? "SUCCESS"
            : "ERROR";

        Console.WriteLine(
            $"[{DateTime.Now:HH:mm:ss}] " +
            $"[{status}] " +
            $"{device.Name} " +
            $"Value: {telemetry.Value:F2} | " +
            $"{response.Message}");
    }
}
