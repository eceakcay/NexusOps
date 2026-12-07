using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexusOps.Domain.Entities;

namespace NexusOps.Infrastructure.Persistence.Configurations;

public sealed class TelemetryConfiguration
    : IEntityTypeConfiguration<Telemetry>
{
    public void Configure(
        EntityTypeBuilder<Telemetry> builder)
    {
        builder.ToTable("TelemetryRecords");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .ValueGeneratedNever();

        builder.Property(t => t.DeviceId)
            .IsRequired();

        builder.Property(t => t.MetricType)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(t => t.Value)
            .IsRequired();

        builder.Property(t => t.Timestamp)
            .IsRequired();

        builder.Property(t => t.CreatedAt)
            .IsRequired();

        builder.Property(t => t.UpdatedAt)
            .IsRequired(false);

        builder.HasOne<Device>()
            .WithMany()
            .HasForeignKey(t => t.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(t => new
        {
            t.DeviceId,
            t.Timestamp
        });

        builder.HasIndex(t => new
        {
            t.DeviceId,
            t.MetricType,
            t.Timestamp
        });
    }
}
