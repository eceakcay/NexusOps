using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

namespace NexusOps.API.Observability;

public static class MetricsExtensions
{
    public static WebApplicationBuilder AddNexusOpsMetrics(
        this WebApplicationBuilder builder)
    {
        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource =>
                resource.AddService("NexusOps.API"))
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddPrometheusExporter();
            });

        return builder;
    }
}
