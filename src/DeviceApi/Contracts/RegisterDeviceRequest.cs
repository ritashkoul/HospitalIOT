using System.ComponentModel.DataAnnotations;

namespace DeviceApi.Contracts;

public sealed record RegisterDeviceRequest
{
    [Required, MaxLength(64)]
    [RegularExpression(ValidationPatterns.SimpleIdentifier, ErrorMessage = ValidationPatterns.SimpleIdentifierMessage)]
    public string SerialNumber { get; init; } = string.Empty;

    [Required, MaxLength(50)]
    public string DeviceType { get; init; } = string.Empty;

    [Required, MaxLength(100)]
    public string Manufacturer { get; init; } = string.Empty;

    [Required, MaxLength(50)]
    [RegularExpression(ValidationPatterns.SimpleIdentifier, ErrorMessage = ValidationPatterns.SimpleIdentifierMessage)]
    public string HospitalId { get; init; } = string.Empty;

    [Required, MaxLength(50)]
    [RegularExpression(ValidationPatterns.SimpleIdentifier, ErrorMessage = ValidationPatterns.SimpleIdentifierMessage)]
    public string Department { get; init; } = string.Empty;

    [Required]
    public ManufacturerIdentityRequest? ManufacturerIdentity { get; init; }
}
