using Microsoft.EntityFrameworkCore;
using NexusOps.Domain.Entities;

namespace NexusOps.Infrastructure.Persistence;

public sealed class NexusOpsDbContext : DbContext
{
    public NexusOpsDbContext(
        DbContextOptions<NexusOpsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Device> Devices =>
        Set<Device>();

    public DbSet<Telemetry> TelemetryRecords =>
        Set<Telemetry>();

    public DbSet<Alert> Alerts =>
        Set<Alert>();

    public DbSet<User> Users =>
        Set<User>();

    public DbSet<RefreshToken> RefreshTokens =>
    Set<RefreshToken>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(NexusOpsDbContext).Assembly);
    }
}
