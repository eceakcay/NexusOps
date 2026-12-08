using System.Net;
using System.Net.Http.Json;
using NexusOps.Application.DTOs.Devices;
using NexusOps.Domain.Enums;
using NexusOps.IntegrationTests.Fixtures;
using Xunit;

namespace NexusOps.IntegrationTests.API;

public class DevicesApiTests : IClassFixture<ApiFixture>
{
    private readonly HttpClient _client;

    public DevicesApiTests(ApiFixture fixture)
    {
        _client = fixture.Client;
    }

    [Fact]
    public async Task PostDevice_ShouldReturn201Created()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/devices",
            CreateRequest());

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var device = await response.Content
            .ReadFromJsonAsync<DeviceResponse>();

        Assert.NotNull(device);
        Assert.NotEqual(Guid.Empty, device.Id);
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task GetDevice_ShouldReturn200OK()
    {
        var device = await CreateDeviceAsync();

        var response = await _client.GetAsync(
            $"/api/devices/{device.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<DeviceResponse>();

        Assert.NotNull(result);
        Assert.Equal(device.Id, result.Id);
    }

    [Fact]
    public async Task GetDevices_ShouldReturnRegisteredDevice()
    {
        var device = await CreateDeviceAsync();

        var response = await _client.GetAsync("/api/devices");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var devices = await response.Content
            .ReadFromJsonAsync<List<DeviceResponse>>();

        Assert.NotNull(devices);
        Assert.Contains(devices, d => d.Id == device.Id);
    }

    [Fact]
    public async Task GetMissingDevice_ShouldReturn404()
    {
        var response = await _client.GetAsync(
            $"/api/devices/{Guid.NewGuid()}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);

        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task PostDevice_WithEmptyName_ShouldReturn400()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/devices",
            new
            {
                name = "",
                type = 1,
                location = "Ankara"
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task PostDevice_WithInvalidType_ShouldReturn400()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/devices",
            new
            {
                name = "Test Sensor",
                type = 99,
                location = "Ankara"
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task PutDevice_ShouldUpdateDevice()
    {
        var device = await CreateDeviceAsync();

        var response = await _client.PutAsJsonAsync(
            $"/api/devices/{device.Id}",
            new
            {
                name = "Updated Sensor",
                location = "Istanbul"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<DeviceResponse>();

        Assert.NotNull(result);
        Assert.Equal("Updated Sensor", result.Name);
        Assert.Equal("Istanbul", result.Location);
    }

    [Fact]
    public async Task PatchStatus_ShouldUpdateDeviceStatus()
    {
        var device = await CreateDeviceAsync();

        var response = await _client.PatchAsJsonAsync(
            $"/api/devices/{device.Id}/status",
            new { status = 2 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<DeviceResponse>();

        Assert.NotNull(result);
        Assert.Equal(DeviceStatus.Maintenance, result.Status);
    }

    [Fact]
    public async Task PostHeartbeat_ShouldSetDeviceOnline()
    {
        var device = await CreateDeviceAsync();

        var response = await _client.PostAsync(
            $"/api/devices/{device.Id}/heartbeat",
            null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<DeviceResponse>();

        Assert.NotNull(result);
        Assert.Equal(DeviceStatus.Online, result.Status);
        Assert.NotNull(result.LastSeenAt);
    }

    [Fact]
    public async Task DeleteDevice_ShouldReturn204()
    {
        var device = await CreateDeviceAsync();

        var response = await _client.DeleteAsync(
            $"/api/devices/{device.Id}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        var getResponse = await _client.GetAsync(
            $"/api/devices/{device.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            getResponse.StatusCode);
    }

    private async Task<DeviceResponse> CreateDeviceAsync()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/devices",
            CreateRequest());

        response.EnsureSuccessStatusCode();

        return (await response.Content
            .ReadFromJsonAsync<DeviceResponse>())!;
    }

    private static object CreateRequest()
    {
        return new
        {
            name = $"Sensor-{Guid.NewGuid():N}",
            type = 1,
            location = "Ankara"
        };
    }
}
