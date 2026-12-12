using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NexusOps.Infrastructure.Persistence;

namespace NexusOps.IntegrationTests.Fixtures;

public sealed class NexusOpsApiFactory
    : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    private readonly string _jwtSigningKey =
        Convert.ToBase64String(
            RandomNumberGenerator.GetBytes(32));

    public NexusOpsApiFactory(
        string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.UseSetting(
            "ConnectionStrings:DefaultConnection",
            _connectionString);

        builder.UseSetting(
            "Jwt:SigningKey",
            _jwtSigningKey);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<NexusOpsDbContext>();

            services.RemoveAll<
                DbContextOptions<NexusOpsDbContext>>();

            services.RemoveAll<
                Microsoft.EntityFrameworkCore.Infrastructure
                    .IDbContextOptionsConfiguration<NexusOpsDbContext>>();

            services.AddDbContext<NexusOpsDbContext>(
                options =>
                    options.UseNpgsql(_connectionString));
        });
    }
}
