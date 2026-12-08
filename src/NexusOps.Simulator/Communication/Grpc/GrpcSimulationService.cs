using Google.Protobuf.WellKnownTypes;
using Grpc.Net.Client;
using NexusOps.Grpc.Contracts;
using NexusOps.Simulator.Models;
using NexusOps.Simulator.Services;

namespace NexusOps.Simulator.Communication.Grpc;

public sealed class GrpcSimulationService
{
    private readonly NexusOpsApiClient _apiClient;
    private readonly TelemetryGenerator _generator;

    public GrpcSimulationService(
        NexusOpsApiClient apiClient,
        TelemetryGenerator generator)
    {
        _apiClient = apiClient;
        _generator = generator;
    }

    public async Task RunAsync(
        string address,
        CancellationToken cancellationToken = default)
    {
        using var channel =
            GrpcChannel.ForAddress(address);

        var client =
            new DeviceGateway.DeviceGatewayClient(
                channel);

        Console.WriteLine(
            $"Connecting to gRPC Server: {address}");

        var device = await InitializeDeviceAsync(
            client,
            cancellationToken);

        var heartbeat = await client.HeartbeatAsync(
            new HeartbeatRequest
            {
                DeviceId = device.Id.ToString()
            },
            deadline: DateTime.UtcNow.AddSeconds(10),
            cancellationToken: cancellationToken);

        Console.WriteLine(
            $"[HEARTBEAT] Device Status: {heartbeat.Status}");

        await SendUnaryTelemetryAsync(
            client,
            device,
            cancellationToken);

        Console.WriteLine();
        Console.WriteLine("gRPC streaming started.");
        Console.WriteLine("Press Ctrl+C to stop.");

        while (!cancellationToken.IsCancellationRequested)
        {
            await SendTelemetryStreamAsync(
                client,
                device,
                cancellationToken);
        }
    }

    private async Task<SimulatedDevice> InitializeDeviceAsync(
        DeviceGateway.DeviceGatewayClient client,
        CancellationToken cancellationToken)
    {
        const string name = "GRPC-Humidity-01";
        const string location = "gRPC Simulation Factory";

        var devices = await _apiClient.GetDevicesAsync(
            cancellationToken);

        var existingDevice = devices.FirstOrDefault(
            device =>
                device.Name == name &&
                device.Type == 4 &&
                device.Location == location);

        if (existingDevice is not null)
        {
            Console.WriteLine(
                $"[REUSED] {existingDevice.Name}");

            return new SimulatedDevice(
                existingDevice.Id,
                existingDevice.Name,
                4,
                4,
                existingDevice.Location);
        }

        var response = await client.RegisterDeviceAsync(
            new RegisterDeviceRequest
            {
                Name = name,
                Type = 4,
                Location = location
            },
            deadline: DateTime.UtcNow.AddSeconds(10),
            cancellationToken: cancellationToken);

        Console.WriteLine(
            $"[REGISTERED] {response.Name}");

        Console.WriteLine(
            $"Device ID: {response.Id}");

        return new SimulatedDevice(
            Guid.Parse(response.Id),
            response.Name,
            4,
            4,
            response.Location);
    }

    private async Task SendUnaryTelemetryAsync(
        DeviceGateway.DeviceGatewayClient client,
        SimulatedDevice device,
        CancellationToken cancellationToken)
    {
        var telemetry = _generator.Generate(device);

        var response = await client.SendTelemetryAsync(
            new NexusOps.Grpc.Contracts.TelemetryRequest
            {
                DeviceId = telemetry.DeviceId.ToString(),
                MetricType = telemetry.MetricType,
                Value = telemetry.Value,
                Timestamp = Timestamp.FromDateTime(
                    telemetry.Timestamp)
            },
            deadline: DateTime.UtcNow.AddSeconds(10),
            cancellationToken: cancellationToken);

        Console.WriteLine(
            $"[UNARY SUCCESS] " +
            $"{device.Name} | " +
            $"Value: {response.Value:F2}");
    }

    private async Task SendTelemetryStreamAsync(
        DeviceGateway.DeviceGatewayClient client,
        SimulatedDevice device,
        CancellationToken cancellationToken)
    {
        using var call = client.StreamTelemetry(
            deadline: DateTime.UtcNow.AddSeconds(60),
            cancellationToken: cancellationToken);

        Console.WriteLine("[STREAM OPENED]");

        for (var i = 0; i < 5; i++)
        {
            await Task.Delay(
                TimeSpan.FromSeconds(5),
                cancellationToken);

            var telemetry = _generator.Generate(device);

            var request =
                new NexusOps.Grpc.Contracts.TelemetryRequest
                {
                    DeviceId = telemetry.DeviceId.ToString(),
                    MetricType = telemetry.MetricType,
                    Value = telemetry.Value,
                    Timestamp = Timestamp.FromDateTime(
                        telemetry.Timestamp)
                };

            await call.RequestStream.WriteAsync(request);

            Console.WriteLine(
                $"[{DateTime.Now:HH:mm:ss}] " +
                $"[STREAM SENT] " +
                $"{device.Name} | " +
                $"Value: {telemetry.Value:F2}");
        }

        await call.RequestStream.CompleteAsync();

        var result = await call.ResponseAsync;

        Console.WriteLine(
            $"[STREAM COMPLETED] " +
            $"Accepted: {result.AcceptedCount} | " +
            $"Rejected: {result.RejectedCount}");

        Console.WriteLine();
    }
}
