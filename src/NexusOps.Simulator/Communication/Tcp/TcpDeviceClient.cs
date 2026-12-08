using System.Net.Sockets;
using System.Text;

namespace NexusOps.Simulator.Communication.Tcp;

public sealed class TcpDeviceClient
{
    public async Task RunAsync(
        string host,
        int port,
        CancellationToken cancellationToken = default)
    {
        using var client = new TcpClient();

        Console.WriteLine(
            $"Connecting to {host}:{port}...");

        using (var connectionTimeout =
            CancellationTokenSource
                .CreateLinkedTokenSource(cancellationToken))
        {
            connectionTimeout.CancelAfter(
                TimeSpan.FromSeconds(10));

            await client.ConnectAsync(
                host,
                port,
                connectionTimeout.Token);
        }

        Console.WriteLine("TCP connection established.");

        using var stream = client.GetStream();

        using var reader = new StreamReader(
            stream,
            Encoding.UTF8,
            leaveOpen: true);

        using var writer = new StreamWriter(
            stream,
            new UTF8Encoding(false),
            leaveOpen: true)
        {
            AutoFlush = true,
            NewLine = "\n"
        };

        var messages = new[]
        {
            "PING",
            "HELLO NEXUSOPS",
            "DEVICE SIMULATOR CONNECTED"
        };

        foreach (var message in messages)
        {
            using var timeoutSource =
                CancellationTokenSource
                    .CreateLinkedTokenSource(
                        cancellationToken);

            timeoutSource.CancelAfter(
                TimeSpan.FromSeconds(10));

            await writer.WriteLineAsync(
                message.AsMemory(),
                timeoutSource.Token);

            Console.WriteLine($"[SENT] {message}");

            var response = await reader.ReadLineAsync(
                timeoutSource.Token);

            if (response is null)
            {
                throw new IOException(
                    "TCP server closed the connection.");
            }

            Console.WriteLine(
                $"[RECEIVED] {response}");
        }

        Console.WriteLine("TCP communication completed.");
    }
}
