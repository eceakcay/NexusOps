using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NexusOps.Infrastructure.Messaging;
using RabbitMQ.Client;

namespace NexusOps.API.HealthChecks;

public sealed class RabbitMqHealthCheck
    : IHealthCheck
{
    private readonly RabbitMqOptions _options;

    public RabbitMqHealthCheck(
        IOptions<RabbitMqOptions> options)
    {
        _options = options.Value;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _options.HostName,
                Port = _options.Port,
                UserName = _options.UserName,
                Password = _options.Password,
                VirtualHost = _options.VirtualHost,
                AutomaticRecoveryEnabled = false,
                RequestedConnectionTimeout =
                    TimeSpan.FromSeconds(3)
            };

            await using var connection =
                await factory.CreateConnectionAsync(
                    cancellationToken);

            await using var channel =
                await connection.CreateChannelAsync(
                    cancellationToken: cancellationToken);

            return channel.IsOpen
                ? HealthCheckResult.Healthy(
                    "RabbitMQ is available.")
                : HealthCheckResult.Degraded(
                    "RabbitMQ channel is unavailable.");
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return HealthCheckResult.Degraded(
                "RabbitMQ connection failed.");
        }
    }
}
