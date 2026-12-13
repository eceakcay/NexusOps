using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexusOps.Application.Interfaces;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Application.Interfaces.Security;
using NexusOps.Infrastructure.Persistence;
using NexusOps.Infrastructure.Persistence.Repositories;
using NexusOps.Infrastructure.Services;
using NexusOps.Infrastructure.Security;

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

        services.AddScoped<
            IDeviceRepository,
            DeviceRepository>();

        services.AddScoped<
            ITelemetryRepository,
            TelemetryRepository>();

        services.AddScoped<
            IAlertRepository,
            AlertRepository>();

        services.AddScoped<
            IUserRepository,
            UserRepository>();

        services.AddScoped<
            IUnitOfWork,
            UnitOfWork>();

        services.AddScoped<
            IDeviceOfflineMonitor,
            DeviceOfflineMonitor>();

        // Password Hashing
        services.AddScoped<
            IPasswordHasher,
            IdentityPasswordHasher>();

        services.AddScoped<
            IRefreshTokenRepository,
            RefreshTokenRepository>();

        services.AddScoped<
            IRefreshTokenGenerator,
            RefreshTokenGenerator>();

        services.AddScoped<
            IAuthenticationTransaction,
            AuthenticationTransaction>();

        return services;
    }
}
