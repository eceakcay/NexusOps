using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexusOps.Application.Interfaces;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Infrastructure.Persistence;
using NexusOps.Infrastructure.Persistence.Repositories;

namespace NexusOps.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<NexusOpsDbContext>(options =>
        {
            options.UseNpgsql(connectionString);
        });

        services.AddScoped<IDeviceRepository, DeviceRepository>();

        services.AddScoped<ITelemetryRepository, TelemetryRepository>();

        services.AddScoped<IAlertRepository, AlertRepository>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
