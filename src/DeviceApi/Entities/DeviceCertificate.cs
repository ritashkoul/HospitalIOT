namespace DeviceApi.Entities;

public class DeviceCertificate
{
    public Guid CertificateId { get; set; }

    public Guid DeviceInternalId { get; set; }

    public CertificateType CertificateType { get; set; }

    public string Thumbprint { get; set; } = string.Empty;

    public string SerialNumber { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;

    public DateTimeOffset? ValidFrom { get; set; }
    public DateTimeOffset? ValidTo { get; set; }

    public CertificateStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }

    public string? PublicKeySha256 { get; set; }
    public string? CertificatePem { get; set; }

    public Device Device { get; set; } = null!;
}
