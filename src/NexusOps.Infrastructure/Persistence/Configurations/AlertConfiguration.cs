using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexusOps.Domain.Entities;

namespace NexusOps.Infrastructure.Persistence.Configurations;

public sealed class AlertConfiguration
    : IEntityTypeConfiguration<Alert>
{
    public void Configure(
        EntityTypeBuilder<Alert> builder)
    {
        builder.ToTable("Alerts");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .ValueGeneratedNever();

        builder.Property(a => a.DeviceId)
            .IsRequired();

        builder.Property(a => a.Message)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(a => a.Severity)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(a => a.Status)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(a => a.CreatedAt)
            .IsRequired();

        builder.Property(a => a.UpdatedAt)
            .IsRequired(false);

        builder.Property(a => a.AcknowledgedAt)
            .IsRequired(false);

        builder.Property(a => a.ResolvedAt)
            .IsRequired(false);

        builder.HasOne<Device>()
            .WithMany()
            .HasForeignKey(a => a.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => a.DeviceId);

        builder.HasIndex(a => a.Status);

        builder.HasIndex(a => a.Severity);

        builder.HasIndex(a => a.CreatedAt);
    }
}
