using System.Net.Http.Json;
using NexusOps.Simulator.Models;

namespace NexusOps.Simulator.Services;

public sealed class NexusOpsApiClient
{
    private readonly HttpClient _httpClient;

    public NexusOpsApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<DeviceResponse> RegisterDeviceAsync(
        string name,
        int type,
        string location,
        CancellationToken cancellationToken = default)
    {
        var request = new
        {
            name,
            type,
            location
        };

        using var response =
            await _httpClient.PostAsJsonAsync(
                "api/devices",
                request,
                cancellationToken);

        await EnsureSuccessAsync(
            response,
            cancellationToken);

        return await response.Content
            .ReadFromJsonAsync<DeviceResponse>(
                cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException(
                "Device response could not be deserialized.");
    }

    public async Task<IReadOnlyList<DeviceResponse>>
        GetDevicesAsync(
            CancellationToken cancellationToken = default)
    {
        using var response =
            await _httpClient.GetAsync(
                "api/devices",
                cancellationToken);

        await EnsureSuccessAsync(
            response,
            cancellationToken);

        return await response.Content
            .ReadFromJsonAsync<List<DeviceResponse>>(
                cancellationToken: cancellationToken)
            ?? new List<DeviceResponse>();
    }

    public async Task SendTelemetryAsync(
        TelemetryRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response =
            await _httpClient.PostAsJsonAsync(
                "api/telemetry",
                request,
                cancellationToken);

        await EnsureSuccessAsync(
            response,
            cancellationToken);
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var error = await response.Content
            .ReadAsStringAsync(cancellationToken);

        throw new HttpRequestException(
            $"API returned {(int)response.StatusCode}: {error}",
            null,
            response.StatusCode);
    }
}
