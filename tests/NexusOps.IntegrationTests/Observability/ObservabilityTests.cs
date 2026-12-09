using System.Net;
using System.Text.Json;
using NexusOps.IntegrationTests.Fixtures;
using Xunit;

namespace NexusOps.IntegrationTests.Observability;

public sealed class ObservabilityTests
    : IClassFixture<ApiFixture>
{
    private const string CorrelationHeader =
        "X-Correlation-ID";

    private readonly HttpClient _client;

    public ObservabilityTests(ApiFixture fixture)
    {
        _client = fixture.Client;
    }

    [Fact]
    public async Task Request_ShouldGenerateCorrelationId()
    {
        using var response =
            await _client.GetAsync("/api/devices");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var correlationId =
            GetCorrelationId(response);

        Assert.True(
            Guid.TryParseExact(
                correlationId,
                "N",
                out _));
    }

    [Fact]
    public async Task Request_ShouldPreserveValidCorrelationId()
    {
        const string correlationId =
            "nexusops-integration-test";

        using var request =
            new HttpRequestMessage(
                HttpMethod.Get,
                "/api/devices");

        request.Headers.Add(
            CorrelationHeader,
            correlationId);

        using var response =
            await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        Assert.Equal(
            correlationId,
            GetCorrelationId(response));
    }

    [Fact]
    public async Task Request_ShouldReplaceInvalidCorrelationId()
    {
        const string invalidId =
            "invalid id!!!";

        using var request =
            new HttpRequestMessage(
                HttpMethod.Get,
                "/api/devices");

        request.Headers.Add(
            CorrelationHeader,
            invalidId);

        using var response =
            await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var correlationId =
            GetCorrelationId(response);

        Assert.NotEqual(
            invalidId,
            correlationId);

        Assert.True(
            Guid.TryParseExact(
                correlationId,
                "N",
                out _));
    }

    [Fact]
    public async Task Request_ShouldReplaceCorrelationIdExceedingLimit()
    {
        var invalidId =
            new string('a', 65);

        using var request =
            new HttpRequestMessage(
                HttpMethod.Get,
                "/api/devices");

        request.Headers.Add(
            CorrelationHeader,
            invalidId);

        using var response =
            await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var correlationId =
            GetCorrelationId(response);

        Assert.NotEqual(
            invalidId,
            correlationId);

        Assert.True(
            Guid.TryParseExact(
                correlationId,
                "N",
                out _));
    }

    [Fact]
    public async Task Liveness_ShouldReturnHealthy()
    {
        using var response =
            await _client.GetAsync("/health/live");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var content =
            await response.Content
                .ReadAsStringAsync();

        Assert.Equal(
            "Healthy",
            content);
    }

    [Fact]
    public async Task Readiness_ShouldReturnHealthy()
    {
        using var response =
            await _client.GetAsync("/health/ready");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var content =
            await response.Content
                .ReadAsStringAsync();

        Assert.Equal(
            "Healthy",
            content);
    }

    [Fact]
    public async Task Health_ShouldReturnDetailedJsonResponse()
    {
        using var response =
            await _client.GetAsync("/health");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        Assert.Equal(
            "application/json",
            response.Content.Headers
                .ContentType?.MediaType);

        var content =
            await response.Content
                .ReadAsStringAsync();

        using var document =
            JsonDocument.Parse(content);

        var root = document.RootElement;

        Assert.Equal(
            "Healthy",
            root.GetProperty("status")
                .GetString());

        Assert.True(
            root.GetProperty("totalDurationMs")
                .GetDouble() >= 0);

        var checks =
            root.GetProperty("checks")
                .EnumerateArray()
                .ToArray();

        Assert.Contains(checks, check =>
            check.GetProperty("name")
                .GetString() == "api"
            &&
            check.GetProperty("status")
                .GetString() == "Healthy");

        Assert.Contains(checks, check =>
            check.GetProperty("name")
                .GetString() == "postgresql"
            &&
            check.GetProperty("status")
                .GetString() == "Healthy");
    }

    [Fact]
    public async Task Metrics_ShouldReturnPrometheusMetrics()
    {
        using var apiResponse =
            await _client.GetAsync("/api/devices");

        Assert.Equal(
            HttpStatusCode.OK,
            apiResponse.StatusCode);

        using var response =
            await _client.GetAsync("/metrics");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var content =
            await response.Content
                .ReadAsStringAsync();

        Assert.Contains(
            "# TYPE",
            content);

        Assert.Contains(
            "target_info",
            content);

        Assert.Contains(
            "NexusOps.API",
            content);

        Assert.Contains(
            "http_server_request_duration",
            content);
    }

    private static string GetCorrelationId(
        HttpResponseMessage response)
    {
        Assert.True(
            response.Headers.TryGetValues(
                CorrelationHeader,
                out var values));

        return Assert.Single(values!);
    }
}
