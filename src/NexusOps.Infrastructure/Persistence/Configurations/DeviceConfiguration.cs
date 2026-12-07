using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexusOps.Domain.Entities;

namespace NexusOps.Infrastructure.Persistence.Configurations;

public sealed class DeviceConfiguration
    : IEntityTypeConfiguration<Device>
{
    public void Configure(
        EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("Devices");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id)
            .ValueGeneratedNever();

        builder.Property(d => d.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(d => d.Type)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(d => d.Status)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(d => d.Location)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(d => d.CreatedAt)
            .IsRequired();

        builder.Property(d => d.UpdatedAt)
            .IsRequired(false);

        builder.Property(d => d.LastSeenAt)
            .IsRequired(false);

        builder.HasIndex(d => d.Status);

        builder.HasIndex(d => d.Type);
    }
}
