using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using NexusOps.IntegrationTests.Fixtures;
using Xunit;

namespace NexusOps.IntegrationTests.Realtime;

public sealed class SignalREventTests
    : IClassFixture<ApiFixture>
{
    private readonly ApiFixture _fixture;

    public SignalREventTests(ApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SignalR_ShouldReceiveTelemetryEvent()
    {
        var deviceId = await RegisterDeviceAsync();

        await using var connection =
            CreateConnection();

        var received =
            new TaskCompletionSource<JsonElement>(
                TaskCreationOptions
                    .RunContinuationsAsynchronously);

        connection.On<JsonElement>(
            "TelemetryReceived",
            payload =>
            {
                if (payload.GetProperty("deviceId")
                    .GetGuid() == deviceId)
                {
                    received.TrySetResult(payload.Clone());
                }
            });

        await connection.StartAsync();

        using var response =
            await _fixture.Client.PostAsJsonAsync(
                "/api/telemetry",
                new
                {
                    deviceId,
                    metricType = 1,
                    value = 65.5,
                    timestamp = DateTime.UtcNow
                });

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var payload = await received.Task.WaitAsync(
            TimeSpan.FromSeconds(10));

        Assert.Equal(
            deviceId,
            payload.GetProperty("deviceId").GetGuid());

        Assert.Equal(
            65.5,
            payload.GetProperty("value").GetDouble());
    }

    [Fact]
    public async Task SignalR_ShouldReceiveAutomaticAlertEvent()
    {
        var deviceId = await RegisterDeviceAsync();

        await using var connection =
            CreateConnection();

        var received =
            new TaskCompletionSource<JsonElement>(
                TaskCreationOptions
                    .RunContinuationsAsynchronously);

        connection.On<JsonElement>(
            "AlertCreated",
            payload =>
            {
                if (payload.GetProperty("deviceId")
                    .GetGuid() == deviceId)
                {
                    received.TrySetResult(payload.Clone());
                }
            });

        await connection.StartAsync();

        using var response =
            await _fixture.Client.PostAsJsonAsync(
                "/api/telemetry",
                new
                {
                    deviceId,
                    metricType = 1,
                    value = 90,
                    timestamp = DateTime.UtcNow
                });

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var payload = await received.Task.WaitAsync(
            TimeSpan.FromSeconds(10));

        Assert.Equal(
            deviceId,
            payload.GetProperty("deviceId").GetGuid());

        Assert.Equal(
            4,
            payload.GetProperty("severity").GetInt32());

        Assert.Contains(
            "HIGH_TEMPERATURE",
            payload.GetProperty("message").GetString()!);
    }

    [Fact]
    public async Task SignalR_ShouldReceiveDeviceStatusChangedEvent()
    {
        var deviceId = await RegisterDeviceAsync();

        await using var connection =
            CreateConnection();

        var received =
            new TaskCompletionSource<JsonElement>(
                TaskCreationOptions
                    .RunContinuationsAsynchronously);

        connection.On<JsonElement>(
            "DeviceStatusChanged",
            payload =>
            {
                if (payload.GetProperty("id")
                    .GetGuid() == deviceId)
                {
                    received.TrySetResult(payload.Clone());
                }
            });

        await connection.StartAsync();

        using var response =
            await _fixture.Client.PostAsync(
                $"/api/devices/{deviceId}/heartbeat",
                null);

        response.EnsureSuccessStatusCode();

        var payload = await received.Task.WaitAsync(
            TimeSpan.FromSeconds(10));

        Assert.Equal(
            1,
            payload.GetProperty("status").GetInt32());
    }

    private HubConnection CreateConnection()
    {
        return new HubConnectionBuilder()
            .WithUrl(
                "https://localhost/hubs/nexusops",
                options =>
                {
                    options.Transports =
                        HttpTransportType.LongPolling;

                    options.HttpMessageHandlerFactory =
                        _ => _fixture.Factory.Server
                            .CreateHandler();
                })
            .Build();
    }

    private async Task<Guid> RegisterDeviceAsync()
    {
        using var response =
            await _fixture.Client.PostAsJsonAsync(
                "/api/devices",
                new
                {
                    name = $"SignalR-Test-{Guid.NewGuid():N}",
                    type = 1,
                    location = "SignalR Test Factory"
                });

        response.EnsureSuccessStatusCode();

        var payload =
            await response.Content
                .ReadFromJsonAsync<JsonElement>();

        return payload.GetProperty("id").GetGuid();
    }
}
