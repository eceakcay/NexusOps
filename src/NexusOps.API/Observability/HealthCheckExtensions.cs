using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NexusOps.API.HealthChecks;

namespace NexusOps.API.Observability;

public static class HealthCheckExtensions
{
    public static WebApplicationBuilder AddNexusOpsHealthChecks(
        this WebApplicationBuilder builder)
    {
        var checks = builder.Services.AddHealthChecks();

        checks.AddCheck(
            "api",
            () => HealthCheckResult.Healthy(),
            tags: new[] { "live", "ready" });

        checks.AddCheck<PostgreSqlHealthCheck>(
            "postgresql",
            failureStatus: HealthStatus.Unhealthy,
            tags: new[] { "ready", "database" },
            timeout: TimeSpan.FromSeconds(5));

        if (builder.Configuration.GetValue<bool>(
            "Redis:Enabled"))
        {
            checks.AddCheck<RedisHealthCheck>(
                "redis",
                failureStatus: HealthStatus.Degraded,
                tags: new[] { "cache" },
                timeout: TimeSpan.FromSeconds(5));
        }

        if (builder.Configuration.GetValue<bool>(
            "RabbitMQ:Enabled"))
        {
            checks.AddCheck<RabbitMqHealthCheck>(
                "rabbitmq",
                failureStatus: HealthStatus.Degraded,
                tags: new[] { "messaging" },
                timeout: TimeSpan.FromSeconds(5));
        }

        return builder;
    }

    public static WebApplication MapNexusOpsHealthChecks(
        this WebApplication app)
    {
        app.MapHealthChecks(
            "/health/live",
            new HealthCheckOptions
            {
                Predicate = check =>
                    check.Tags.Contains("live")
            });

        app.MapHealthChecks(
            "/health/ready",
            new HealthCheckOptions
            {
                Predicate = check =>
                    check.Tags.Contains("ready")
            });

        if (app.Environment.IsDevelopment())
        {
            app.MapHealthChecks(
                "/health",
                new HealthCheckOptions
                {
                    ResponseWriter = WriteResponseAsync
                });
        }

        return app;
    }

    private static Task WriteResponseAsync(
        HttpContext context,
        HealthReport report)
    {
        return context.Response.WriteAsJsonAsync(
            new
            {
                status = report.Status.ToString(),

                totalDurationMs =
                    report.TotalDuration.TotalMilliseconds,

                checks = report.Entries.Select(entry => new
                {
                    name = entry.Key,

                    status =
                        entry.Value.Status.ToString(),

                    description =
                        entry.Value.Description,

                    durationMs =
                        entry.Value.Duration.TotalMilliseconds
                })
            });
    }
}
