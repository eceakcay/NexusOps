using NexusOps.Simulator.Configuration;
using NexusOps.Simulator.Services;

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
    await simulationService.RunAsync(
        cancellationTokenSource.Token);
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
