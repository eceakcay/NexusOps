using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Options;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

namespace NexusOps.API.Communication.Tcp;

public sealed class TcpServerService : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly TcpServerOptions _options;
    private readonly ILogger<TcpServerService> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    public TcpServerService(
        IOptions<TcpServerOptions> options,
        ILogger<TcpServerService> logger,
        IServiceScopeFactory scopeFactory)
    {
        _options = options.Value;
        _logger = logger;
        _scopeFactory = scopeFactory;
    }


    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation(
                "TCP Server is disabled.");

            return;
        }

        var listener = new TcpListener(
            IPAddress.Parse(_options.Host),
            _options.Port);

        using var connectionSlots = new SemaphoreSlim(
            _options.MaxConnections);

        var clientTasks = new List<Task>();

        listener.Start();

        _logger.LogInformation(
            "TCP Server listening on {Host}:{Port}",
            _options.Host,
            _options.Port);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await connectionSlots.WaitAsync(
                    stoppingToken);

                TcpClient client;

                try
                {
                    client = await listener
                        .AcceptTcpClientAsync(stoppingToken);
                }
                catch
                {
                    connectionSlots.Release();
                    throw;
                }

                clientTasks.RemoveAll(
                    task => task.IsCompletedSuccessfully);

                clientTasks.Add(
                    HandleConnectionAsync(
                        client,
                        connectionSlots,
                        stoppingToken));
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Normal application shutdown.
        }
        finally
        {
            listener.Stop();

            await Task.WhenAll(clientTasks);

            _logger.LogInformation(
                "TCP Server stopped.");
        }
    }

    private async Task HandleConnectionAsync(
        TcpClient client,
        SemaphoreSlim connectionSlots,
        CancellationToken stoppingToken)
    {
        try
        {
            using (client)
            {
                await HandleClientAsync(
                    client,
                    stoppingToken);
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Normal application shutdown.
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning(
                "TCP client timed out.");
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "TCP client connection failed.");
        }
        finally
        {
            connectionSlots.Release();
        }
    }

    private async Task HandleClientAsync(
        TcpClient client,
        CancellationToken stoppingToken)
    {
        var endpoint =
            client.Client.RemoteEndPoint?.ToString()
            ?? "Unknown";

        _logger.LogInformation(
            "TCP client connected: {Endpoint}",
            endpoint);

        try
        {
            using var stream = client.GetStream();

            var buffer = new byte[1024];

            var messageBuffer = new List<byte>();

            while (!stoppingToken.IsCancellationRequested)
            {
                using var timeoutSource =
                    CancellationTokenSource
                        .CreateLinkedTokenSource(
                            stoppingToken);

                timeoutSource.CancelAfter(
                    TimeSpan.FromSeconds(
                        _options.IdleTimeoutSeconds));

                var bytesRead = await stream.ReadAsync(
                    buffer.AsMemory(),
                    timeoutSource.Token);

                if (bytesRead == 0)
                {
                    break;
                }

                for (var i = 0; i < bytesRead; i++)
                {
                    var currentByte = buffer[i];

                    if (currentByte == (byte)'\n')
                    {
                        var message = Encoding.UTF8
                            .GetString(
                                messageBuffer.ToArray())
                            .TrimEnd('\r');

                        messageBuffer.Clear();

                        _logger.LogInformation(
                            "TCP message from {Endpoint}: {Message}",
                            endpoint,
                            message);

                        var response = await CreateResponseAsync(
    message,
    timeoutSource.Token);

                        await SendResponseAsync(
                            stream,
                            response,
                            timeoutSource.Token);

                        continue;
                    }

                    if (messageBuffer.Count >=
                        _options.MaxMessageBytes)
                    {
                        await SendResponseAsync(
                            stream,
                            "ERROR: MESSAGE_TOO_LARGE",
                            timeoutSource.Token);

                        return;
                    }

                    messageBuffer.Add(currentByte);
                }
            }
        }
        finally
        {
            _logger.LogInformation(
                "TCP client disconnected: {Endpoint}",
                endpoint);
        }
    }

    private async Task<string> CreateResponseAsync(
        string message,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return "ERROR: EMPTY_MESSAGE";
        }

        if (message.Equals(
            "PING",
            StringComparison.OrdinalIgnoreCase))
        {
            return "PONG";
        }

        if (!message.TrimStart().StartsWith("{"))
        {
            return $"ACK: {message}";
        }

        await using var scope =
            _scopeFactory.CreateAsyncScope();

        var handler = scope.ServiceProvider
            .GetRequiredService<TcpMessageHandler>();

        var response = await handler.HandleAsync(
            message,
            cancellationToken);

        return JsonSerializer.Serialize(
            response,
            JsonOptions);
    }


    private static async Task SendResponseAsync(
        NetworkStream stream,
        string response,
        CancellationToken cancellationToken)
    {
        var data = Encoding.UTF8.GetBytes(
            response + "\n");

        await stream.WriteAsync(
            data.AsMemory(),
            cancellationToken);
    }
}
