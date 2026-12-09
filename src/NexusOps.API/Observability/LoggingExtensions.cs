using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace NexusOps.API.Observability;

public static class LoggingExtensions
{
    public static WebApplicationBuilder AddNexusOpsLogging(
        this WebApplicationBuilder builder)
    {
        builder.Services.AddSerilog((services, configuration) =>
        {
            configuration
                .MinimumLevel.Information()
                .MinimumLevel.Override(
                    "Microsoft.AspNetCore",
                    LogEventLevel.Warning)
                .MinimumLevel.Override(
                    "Microsoft.EntityFrameworkCore.Database.Command",
                    LogEventLevel.Warning)
                .MinimumLevel.Override(
                    "NexusOps.Infrastructure.Caching",
                    LogEventLevel.Debug)
                .Enrich.FromLogContext()
                .Enrich.WithProperty(
                    "Application",
                    "NexusOps")
                .Enrich.WithProperty(
                    "Environment",
                    builder.Environment.EnvironmentName)
                .WriteTo.Console(
                    outputTemplate:
                    "[{Timestamp:HH:mm:ss} {Level:u3}] " +
                    "[{CorrelationId}] " +
                    "{SourceContext} - " +
                    "{Message:lj}{NewLine}{Exception}")
                .WriteTo.File(
                    new CompactJsonFormatter(),
                    path: "logs/nexusops-.json",
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 14,
                    fileSizeLimitBytes: 10 * 1024 * 1024,
                    rollOnFileSizeLimit: true);
        });

        return builder;
    }
}
