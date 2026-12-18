using System.ComponentModel.DataAnnotations;

namespace DeviceApi.Contracts;

public sealed record ManufacturerIdentityRequest
{
    [Required]
    [RegularExpression(ValidationPatterns.Sha256Thumbprint, ErrorMessage = ValidationPatterns.Sha256ThumbprintMessage)]
    public string CertificateThumbprint { get; init; } = string.Empty;

    [Required, MaxLength(64)]
    [RegularExpression(ValidationPatterns.CertificateSerialNumber, ErrorMessage = ValidationPatterns.CertificateSerialNumberMessage)]
    public string CertificateSerialNumber { get; init; } = string.Empty;

    [Required, MaxLength(512)]
    public string Issuer { get; init; } = string.Empty;

    [Required, MaxLength(512)]
    public string Subject { get; init; } = string.Empty;
}
