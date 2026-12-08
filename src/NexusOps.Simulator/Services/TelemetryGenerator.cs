using NexusOps.Simulator.Models;

namespace NexusOps.Simulator.Services;

public sealed class TelemetryGenerator
{
    private readonly Dictionary<Guid, double> _energyValues =
        new();

    public TelemetryRequest Generate(SimulatedDevice device)
    {
        var value = device.MetricType switch
        {
            1 => GenerateValue(20, 90),
            2 => GenerateValue(4, 10),
            3 => GenerateEnergy(device.Id),
            4 => GenerateValue(30, 80),
            5 => Random.Shared.Next(0, 2),

            _ => throw new ArgumentOutOfRangeException(
                nameof(device.MetricType),
                "Unsupported metric type.")
        };

        return new TelemetryRequest(
            device.Id,
            device.MetricType,
            value,
            DateTime.UtcNow);
    }

    private static double GenerateValue(
        double min,
        double max)
    {
        return Math.Round(
            min + Random.Shared.NextDouble() * (max - min),
            2);
    }

    private double GenerateEnergy(Guid deviceId)
    {
        if (!_energyValues.TryGetValue(
            deviceId, out var currentValue))
        {
            currentValue = 100;
        }

        currentValue += GenerateValue(0.01, 0.15);

        currentValue = Math.Round(currentValue, 2);

        _energyValues[deviceId] = currentValue;

        return currentValue;
    }
}
