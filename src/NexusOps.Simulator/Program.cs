using NexusOps.Simulator.Configuration;
using NexusOps.Simulator.Services;
using NexusOps.Simulator.Communication.Tcp;
using NexusOps.Simulator.Communication.Grpc;
using NexusOps.Simulator.Communication.SignalR;

Console.WriteLine("====================================");
Console.WriteLine("     NEXUSOPS DEVICE SIMULATOR");
Console.WriteLine("====================================");

var options = new SimulatorOptions
{
    ApiBaseUrl = "http://localhost:5104/",
    IntervalSeconds = 5
};

using var cancellationTokenSource =
    new CancellationTokenSource();

Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;

    Console.WriteLine();
    Console.WriteLine("Stopping simulation...");

    cancellationTokenSource.Cancel();
};

using var httpClient = new HttpClient
{
    BaseAddress = new Uri(options.ApiBaseUrl),
    Timeout = TimeSpan.FromSeconds(10)
};

var apiClient = new NexusOpsApiClient(httpClient);
var generator = new TelemetryGenerator();

var simulationService =
    new DeviceSimulationService(
        apiClient,
        generator,
        options);

try
{

    if (args.Contains("--signalr"))
    {
        var listener = new SignalREventListener();

        await listener.RunAsync(
            "http://localhost:5104/hubs/nexusops",
            cancellationTokenSource.Token);

        return;
    }

    var useTcp = args.Any(argument =>
        argument.Equals(
            "--tcp",
            StringComparison.OrdinalIgnoreCase));

    var useGrpc = args.Any(argument =>
        argument.Equals(
            "--grpc",
            StringComparison.OrdinalIgnoreCase));

    if (useGrpc)
    {
        var grpcSimulationService =
            new GrpcSimulationService(
                apiClient,
                generator);

        await grpcSimulationService.RunAsync(
            "http://localhost:5105",
            cancellationTokenSource.Token);
    }
    else if (useTcp)
    {
        using var tcpClient = new TcpDeviceClient();

        var tcpSimulationService =
            new TcpSimulationService(
                tcpClient,
                apiClient,
                generator);

        await tcpSimulationService.RunAsync(
            "127.0.0.1",
            9000,
            cancellationTokenSource.Token);
    }
    else
    {
        await simulationService.RunAsync(
            cancellationTokenSource.Token);
    }
}


catch (OperationCanceledException)
    when (cancellationTokenSource.IsCancellationRequested)
{
    Console.WriteLine("Simulation stopped.");
}
catch (Exception exception)
{
    Console.Error.WriteLine(
        $"Fatal error: {exception.Message}");

    Environment.ExitCode = 1;
}
finally
{
    Console.WriteLine("Simulator shutdown completed.");
}
