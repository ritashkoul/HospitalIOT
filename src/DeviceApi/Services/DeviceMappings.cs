using DeviceApi.Contracts;
using DeviceApi.Entities;

namespace DeviceApi.Services;

public static class DeviceMappings
{
    public static DeviceResponse ToResponse(this Device device) => new(
        device.DeviceId,
        device.SerialNumber,
        device.DeviceType,
        device.Manufacturer,
        device.HospitalId,
        device.Department,
        device.Status.ToString(),
        device.CreatedAt,
        device.UpdatedAt);

    public static DeviceSummaryResponse ToSummary(this Device device) => new(
        device.DeviceId,
        device.SerialNumber,
        device.DeviceType,
        device.Manufacturer,
        device.Department,
        device.Status.ToString());

    public static DeviceCertificateResponse ToResponse(this DeviceCertificate certificate) => new(
        certificate.CertificateType.ToString(),
        certificate.Thumbprint,
        certificate.SerialNumber,
        certificate.Issuer,
        certificate.Subject,
        certificate.ValidFrom,
        certificate.ValidTo,
        certificate.Status.ToString(),
        certificate.CreatedAt,
        certificate.RevokedAt);
}
