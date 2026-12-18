using System.ComponentModel.DataAnnotations;

namespace DeviceApi.Contracts;

public sealed record ProvisionCertificateRequest
{
    [Required, MaxLength(16384)]
    public string CsrPem { get; init; } = string.Empty;
}
