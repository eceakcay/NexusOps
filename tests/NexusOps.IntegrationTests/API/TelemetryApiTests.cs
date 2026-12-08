using System.Net;
using System.Net.Http.Json;
using NexusOps.Application.DTOs.Devices;
using NexusOps.Application.DTOs.Telemetry;
using NexusOps.Domain.Enums;
using NexusOps.IntegrationTests.Fixtures;
using Xunit;

namespace NexusOps.IntegrationTests.API;

public class TelemetryApiTests : IClassFixture<ApiFixture>
{
    private readonly HttpClient _client;

    public TelemetryApiTests(ApiFixture fixture)
    {
        _client = fixture.Client;
    }

    [Fact]
    public async Task PostTelemetry_ShouldReturn201()
    {
        var device = await CreateDeviceAsync();

        var response = await _client.PostAsJsonAsync(
            "/api/telemetry",
            CreateTelemetryRequest(device.Id));

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var telemetry = await response.Content
            .ReadFromJsonAsync<TelemetryResponse>();

        Assert.NotNull(telemetry);
        Assert.Equal(device.Id, telemetry.DeviceId);
        Assert.Equal(26.5, telemetry.Value);
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task GetTelemetry_ShouldReturn200()
    {
        var device = await CreateDeviceAsync();
        var telemetry = await RecordAsync(device.Id);

        var response = await _client.GetAsync(
            $"/api/telemetry/{telemetry.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<TelemetryResponse>();

        Assert.NotNull(result);
        Assert.Equal(telemetry.Id, result.Id);
    }

    [Fact]
    public async Task GetDeviceTelemetry_ShouldReturnRecords()
    {
        var device = await CreateDeviceAsync();
        var telemetry = await RecordAsync(device.Id);

        var response = await _client.GetAsync(
            $"/api/telemetry/device/{device.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<List<TelemetryResponse>>();

        Assert.NotNull(result);
        Assert.Contains(result, t => t.Id == telemetry.Id);
    }

    [Fact]
    public async Task GetLatestTelemetry_ShouldReturnLatestRecord()
    {
        var device = await CreateDeviceAsync();
        var telemetry = await RecordAsync(device.Id);

        var response = await _client.GetAsync(
            $"/api/telemetry/device/{device.Id}/latest?metricType=1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<TelemetryResponse>();

        Assert.NotNull(result);
        Assert.Equal(telemetry.Id, result.Id);
    }

    [Fact]
    public async Task PostTelemetry_WithIncompatibleMetric_ShouldReturn400()
    {
        var device = await CreateDeviceAsync();

        var response = await _client.PostAsJsonAsync(
            "/api/telemetry",
            new
            {
                deviceId = device.Id,
                metricType = 4,
                value = 65,
                timestamp = DateTime.UtcNow
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task PostTelemetry_WithMissingValue_ShouldReturn400()
    {
        var device = await CreateDeviceAsync();

        var response = await _client.PostAsJsonAsync(
            "/api/telemetry",
            new
            {
                deviceId = device.Id,
                metricType = 1,
                timestamp = DateTime.UtcNow
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task PostTelemetry_ShouldUpdateDeviceHeartbeat()
    {
        var device = await CreateDeviceAsync();

        await RecordAsync(device.Id);

        var result = await _client
            .GetFromJsonAsync<DeviceResponse>(
                $"/api/devices/{device.Id}");

        Assert.NotNull(result);
        Assert.Equal(DeviceStatus.Online, result.Status);
        Assert.NotNull(result.LastSeenAt);
    }

    [Fact]
    public async Task DeleteDevice_WithTelemetry_ShouldReturn409()
    {
        var device = await CreateDeviceAsync();

        await RecordAsync(device.Id);

        var response = await _client.DeleteAsync(
            $"/api/devices/{device.Id}");

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }

    [Fact]
    public async Task GetTelemetryByDateRange_ShouldReturnRecords()
    {
        var device = await CreateDeviceAsync();

        var telemetry = await RecordAsync(device.Id);

        var start = Uri.EscapeDataString(
            telemetry.Timestamp.AddMinutes(-5).ToString("O"));

        var end = Uri.EscapeDataString(
            telemetry.Timestamp.AddMinutes(5).ToString("O"));

        var response = await _client.GetAsync(
            $"/api/telemetry/device/{device.Id}/range" +
            $"?startDate={start}&endDate={end}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var records = await response.Content
            .ReadFromJsonAsync<List<TelemetryResponse>>();

        Assert.NotNull(records);
        Assert.Contains(records, t => t.Id == telemetry.Id);
    }

    private async Task<DeviceResponse> CreateDeviceAsync()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/devices",
            new
            {
                name = $"Sensor-{Guid.NewGuid():N}",
                type = 1,
                location = "Ankara"
            });

        response.EnsureSuccessStatusCode();

        return (await response.Content
            .ReadFromJsonAsync<DeviceResponse>())!;
    }

    private async Task<TelemetryResponse> RecordAsync(
        Guid deviceId)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/telemetry",
            CreateTelemetryRequest(deviceId));

        response.EnsureSuccessStatusCode();

        return (await response.Content
            .ReadFromJsonAsync<TelemetryResponse>())!;
    }

    private static object CreateTelemetryRequest(Guid deviceId)
    {
        return new
        {
            deviceId,
            metricType = 1,
            value = 26.5,
            timestamp = DateTime.UtcNow
        };
    }
}
