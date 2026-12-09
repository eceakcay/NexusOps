using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;

namespace NexusOps.Simulator.Communication.SignalR;

public sealed class SignalREventListener
{
    private static readonly string[] EventNames =
    [
        "TelemetryReceived",
        "DeviceStatusChanged",
        "AlertCreated",
        "AlertAcknowledged",
        "AlertResolved"
    ];

    public async Task RunAsync(
        string hubUrl,
        CancellationToken cancellationToken = default)
    {
        await using var connection =
            new HubConnectionBuilder()
                .WithUrl(hubUrl)
                .WithAutomaticReconnect()
                .Build();

        foreach (var eventName in EventNames)
        {
            connection.On<JsonElement>(
                eventName,
                payload =>
                {
                    Console.WriteLine(
                        $"[{DateTime.Now:HH:mm:ss}] " +
                        $"[{eventName}]");

                    Console.WriteLine(
                        JsonSerializer.Serialize(
                            payload,
                            new JsonSerializerOptions
                            {
                                WriteIndented = true
                            }));

                    Console.WriteLine();
                });
        }

        connection.Reconnecting += error =>
        {
            Console.WriteLine(
                "[RECONNECTING] SignalR connection lost.");

            return Task.CompletedTask;
        };

        connection.Reconnected += connectionId =>
        {
            Console.WriteLine(
                $"[RECONNECTED] {connectionId}");

            return Task.CompletedTask;
        };

        connection.Closed += error =>
        {
            Console.WriteLine(
                "[DISCONNECTED] SignalR connection closed.");

            return Task.CompletedTask;
        };

        try
        {
            Console.WriteLine(
                $"Connecting to SignalR: {hubUrl}");

            await connection.StartAsync(
                cancellationToken);

            Console.WriteLine(
                $"[CONNECTED] {connection.ConnectionId}");

            Console.WriteLine(
                "Listening for NexusOps real-time events.");

            Console.WriteLine(
                "Press Ctrl+C to stop.");

            await Task.Delay(
                Timeout.Infinite,
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            Console.WriteLine(
                "SignalR listener stopping...");
        }
        finally
        {
            await connection.StopAsync();

            Console.WriteLine(
                "SignalR listener stopped.");
        }
    }
}
