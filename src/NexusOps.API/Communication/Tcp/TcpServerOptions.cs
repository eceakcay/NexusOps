namespace NexusOps.API.Communication.Tcp;

public sealed class TcpServerOptions
{
    public const string SectionName = "TcpServer";

    public bool Enabled { get; init; }

    public string Host { get; init; } = "127.0.0.1";

    public int Port { get; init; } = 9000;

    public int MaxConnections { get; init; } = 50;

    public int MaxMessageBytes { get; init; } = 4096;

    public int IdleTimeoutSeconds { get; init; } = 60;
}
