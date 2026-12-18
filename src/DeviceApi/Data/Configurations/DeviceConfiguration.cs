using DeviceApi.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DeviceApi.Data.Configurations;

public class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public const string DeviceNumberSequence = "device_number_seq";

    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.HasKey(d => d.Id);

        builder.Property(d => d.DeviceId)
            .HasMaxLength(32)
            .HasDefaultValueSql($"'DEVICE-' || nextval('{DeviceNumberSequence}')");

        builder.Property(d => d.SerialNumber).HasMaxLength(64).IsRequired();
        builder.Property(d => d.DeviceType).HasMaxLength(50).IsRequired();
        builder.Property(d => d.Manufacturer).HasMaxLength(100).IsRequired();
        builder.Property(d => d.HospitalId).HasMaxLength(50).IsRequired();
        builder.Property(d => d.Department).HasMaxLength(50).IsRequired();

        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(32);

        builder.Property(d => d.Version).IsRowVersion();

        builder.HasIndex(d => d.DeviceId).IsUnique();
        builder.HasIndex(d => new { d.Manufacturer, d.SerialNumber }).IsUnique();

        builder.HasIndex(d => new { d.HospitalId, d.Department, d.Status });
        builder.HasIndex(d => new { d.CreatedAt, d.Id });
    }
}
