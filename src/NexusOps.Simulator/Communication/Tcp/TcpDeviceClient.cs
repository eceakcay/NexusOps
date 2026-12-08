using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using NexusOps.Simulator.Communication.Tcp.Models;

namespace NexusOps.Simulator.Communication.Tcp;

public sealed class TcpDeviceClient : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly TcpClient _client = new();

    private StreamReader? _reader;
    private StreamWriter? _writer;

    public async Task ConnectAsync(
        string host,
        int port,
        CancellationToken cancellationToken = default)
    {
        using var timeoutSource =
            CancellationTokenSource
                .CreateLinkedTokenSource(cancellationToken);

        timeoutSource.CancelAfter(
            TimeSpan.FromSeconds(10));

        await _client.ConnectAsync(
            host,
            port,
            timeoutSource.Token);

        var stream = _client.GetStream();

        _reader = new StreamReader(
            stream,
            Encoding.UTF8,
            leaveOpen: true);

        _writer = new StreamWriter(
            stream,
            new UTF8Encoding(false),
            leaveOpen: true)
        {
            AutoFlush = true,
            NewLine = "\n"
        };

        Console.WriteLine(
            $"Connected to TCP Server {host}:{port}");
    }

    public async Task<string> SendRawAsync(
        string message,
        CancellationToken cancellationToken = default)
    {
        if (_reader is null || _writer is null)
        {
            throw new InvalidOperationException(
                "TCP client is not connected.");
        }

        using var timeoutSource =
            CancellationTokenSource
                .CreateLinkedTokenSource(cancellationToken);

        timeoutSource.CancelAfter(
            TimeSpan.FromSeconds(10));

        await _writer.WriteLineAsync(
            message.AsMemory(),
            timeoutSource.Token);

        return await _reader.ReadLineAsync(
            timeoutSource.Token)
            ?? throw new IOException(
                "TCP server closed the connection.");
    }

    public async Task<TcpResponse> SendAsync(
        string type,
        object payload,
        CancellationToken cancellationToken = default)
    {
        var request = new TcpRequest(
            type,
            payload);

        var json = JsonSerializer.Serialize(
            request,
            JsonOptions);

        var response = await SendRawAsync(
            json,
            cancellationToken);

        return JsonSerializer.Deserialize<TcpResponse>(
            response,
            JsonOptions)
            ?? throw new InvalidOperationException(
                "Invalid TCP response.");
    }

    public void Dispose()
    {
        _writer?.Dispose();
        _reader?.Dispose();
        _client.Dispose();
    }
}
