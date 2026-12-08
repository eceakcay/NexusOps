namespace NexusOps.Simulator.Configuration;

public sealed class SimulatorOptions
{
    public string ApiBaseUrl { get; init; } =
        "http://localhost:5104/";

    public int IntervalSeconds { get; init; } = 5;
}
