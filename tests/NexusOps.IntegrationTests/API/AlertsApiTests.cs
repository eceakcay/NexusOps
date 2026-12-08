using System.Net;
using System.Net.Http.Json;
using NexusOps.Application.DTOs.Alerts;
using NexusOps.Application.DTOs.Devices;
using NexusOps.Domain.Enums;
using NexusOps.IntegrationTests.Fixtures;
using Xunit;

namespace NexusOps.IntegrationTests.API;

public class AlertsApiTests : IClassFixture<ApiFixture>
{
    private readonly HttpClient _client;

    public AlertsApiTests(ApiFixture fixture)
    {
        _client = fixture.Client;
    }

    [Fact]
    public async Task PostAlert_ShouldReturn201()
    {
        var device = await CreateDeviceAsync();

        var response = await _client.PostAsJsonAsync(
            "/api/alerts",
            new
            {
                deviceId = device.Id,
                message = "Temperature threshold exceeded",
                severity = 4
            });

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<AlertResponse>();

        Assert.NotNull(result);
        Assert.Equal(AlertStatus.Open, result.Status);
        Assert.Equal(AlertSeverity.Critical, result.Severity);
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task GetAlert_ShouldReturn200()
    {
        var alert = await CreateAlertAsync();

        var response = await _client.GetAsync(
            $"/api/alerts/{alert.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<AlertResponse>();

        Assert.NotNull(result);
        Assert.Equal(alert.Id, result.Id);
    }

    [Fact]
    public async Task GetMissingAlert_ShouldReturn404()
    {
        var response = await _client.GetAsync(
            $"/api/alerts/{Guid.NewGuid()}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task GetDeviceAlerts_ShouldReturnRecords()
    {
        var alert = await CreateAlertAsync();

        var result = await _client
            .GetFromJsonAsync<List<AlertResponse>>(
                $"/api/alerts/device/{alert.DeviceId}");

        Assert.NotNull(result);
        Assert.Contains(result, a => a.Id == alert.Id);
    }

    [Fact]
    public async Task GetAlertsByStatus_ShouldFilterRecords()
    {
        var alert = await CreateAlertAsync();

        var result = await _client
            .GetFromJsonAsync<List<AlertResponse>>(
                "/api/alerts/status?status=0");

        Assert.NotNull(result);
        Assert.Contains(result, a => a.Id == alert.Id);

        Assert.All(
            result,
            a => Assert.Equal(AlertStatus.Open, a.Status));
    }

    [Fact]
    public async Task GetAlertsBySeverity_ShouldFilterRecords()
    {
        var alert = await CreateAlertAsync();

        var result = await _client
            .GetFromJsonAsync<List<AlertResponse>>(
                "/api/alerts/severity?severity=4");

        Assert.NotNull(result);
        Assert.Contains(result, a => a.Id == alert.Id);

        Assert.All(
            result,
            a => Assert.Equal(
                AlertSeverity.Critical,
                a.Severity));
    }

    [Fact]
    public async Task AcknowledgeAlert_ShouldUpdateStatus()
    {
        var alert = await CreateAlertAsync();

        var response = await _client.PatchAsync(
            $"/api/alerts/{alert.Id}/acknowledge",
            null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<AlertResponse>();

        Assert.NotNull(result);
        Assert.Equal(AlertStatus.Acknowledged, result.Status);
        Assert.NotNull(result.AcknowledgedAt);
    }

    [Fact]
    public async Task ResolveAlert_ShouldUpdateStatus()
    {
        var alert = await CreateAlertAsync();

        var acknowledgeResponse = await _client.PatchAsync(
            $"/api/alerts/{alert.Id}/acknowledge",
            null);

        acknowledgeResponse.EnsureSuccessStatusCode();

        var response = await _client.PatchAsync(
            $"/api/alerts/{alert.Id}/resolve",
            null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<AlertResponse>();

        Assert.NotNull(result);
        Assert.Equal(AlertStatus.Resolved, result.Status);
        Assert.NotNull(result.ResolvedAt);
    }

    [Fact]
    public async Task ResolveOpenAlert_ShouldReturn400()
    {
        var alert = await CreateAlertAsync();

        var response = await _client.PatchAsync(
            $"/api/alerts/{alert.Id}/resolve",
            null);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task PostAlert_WithEmptyMessage_ShouldReturn400()
    {
        var device = await CreateDeviceAsync();

        var response = await _client.PostAsJsonAsync(
            "/api/alerts",
            new
            {
                deviceId = device.Id,
                message = "",
                severity = 4
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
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

    private async Task<AlertResponse> CreateAlertAsync()
    {
        var device = await CreateDeviceAsync();

        var response = await _client.PostAsJsonAsync(
            "/api/alerts",
            new
            {
                deviceId = device.Id,
                message = "Critical temperature warning",
                severity = 4
            });

        response.EnsureSuccessStatusCode();

        return (await response.Content
            .ReadFromJsonAsync<AlertResponse>())!;
    }
}
