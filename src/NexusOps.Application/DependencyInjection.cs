using Microsoft.Extensions.DependencyInjection;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Application.Services;

namespace NexusOps.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddScoped<
            IDeviceService,
            DeviceService>();

        services.AddScoped<
            ITelemetryService,
            TelemetryService>();

        services.AddScoped<
            IAlertService,
            AlertService>();

        services.AddScoped<
            IAlertEvaluationService,
            AlertEvaluationService>();

        services.AddScoped<
            IAuthenticationService,
            AuthenticationService>();

        return services;
    }
}
