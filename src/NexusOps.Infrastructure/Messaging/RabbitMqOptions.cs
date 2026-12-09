namespace NexusOps.Infrastructure.Messaging;

public sealed class RabbitMqOptions
{
    public const string SectionName =
        "RabbitMQ";

    public bool Enabled { get; init; }

    public bool ConsumerEnabled { get; init; } = true;

    public string HostName { get; init; } =
        "127.0.0.1";

    public int Port { get; init; } = 5672;

    public string UserName { get; init; } =
        "nexusops";

    public string Password { get; init; } =
        string.Empty;

    public string VirtualHost { get; init; } =
        "/";

    public int PublishTimeoutSeconds { get; init; } =
        5;
}
