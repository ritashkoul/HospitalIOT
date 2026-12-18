using DeviceApi.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DeviceApi.Data.Configurations;

public class DeviceCertificateConfiguration : IEntityTypeConfiguration<DeviceCertificate>
{
    public void Configure(EntityTypeBuilder<DeviceCertificate> builder)
    {
        builder.HasKey(c => c.CertificateId);

        builder.Property(c => c.CertificateType).HasConversion<string>().HasMaxLength(32);
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(c => c.Thumbprint).HasMaxLength(64).IsFixedLength().IsRequired();
        builder.Property(c => c.SerialNumber).HasMaxLength(64).IsRequired();
        builder.Property(c => c.Issuer).HasMaxLength(512).IsRequired();
        builder.Property(c => c.Subject).HasMaxLength(512).IsRequired();
        builder.Property(c => c.PublicKeySha256).HasMaxLength(64).IsFixedLength();

        builder.HasOne(c => c.Device)
            .WithMany(d => d.Certificates)
            .HasForeignKey(c => c.DeviceInternalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.Thumbprint).IsUnique();

        builder.HasIndex(c => new { c.Issuer, c.SerialNumber }).IsUnique();

        builder.HasIndex(c => c.DeviceInternalId)
            .IsUnique()
            .HasFilter("certificate_type = 'HospitalOperational' AND status = 'Active'")
            .HasDatabaseName("ix_device_certificates_one_active_operational");
    }
}
