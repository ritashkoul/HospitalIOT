using System.ComponentModel.DataAnnotations;

namespace AdminWebApp.Models;

public sealed class RegisterDeviceForm
{
    [Required, Display(Name = "Serial number")]
    public string SerialNumber { get; set; } = string.Empty;

    [Required, Display(Name = "Device type")]
    public string DeviceType { get; set; } = "InfusionPump";

    [Required]
    public string Manufacturer { get; set; } = string.Empty;

    [Required, Display(Name = "Hospital id")]
    public string HospitalId { get; set; } = string.Empty;

    [Required]
    public string Department { get; set; } = string.Empty;

    [Required, Display(Name = "Certificate thumbprint (SHA-256)")]
    public string CertificateThumbprint { get; set; } = string.Empty;

    [Required, Display(Name = "Certificate serial number")]
    public string CertificateSerialNumber { get; set; } = string.Empty;

    [Required, Display(Name = "Certificate issuer")]
    public string Issuer { get; set; } = string.Empty;

    [Required, Display(Name = "Certificate subject")]
    public string Subject { get; set; } = string.Empty;
}
