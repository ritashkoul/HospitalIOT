using DeviceApi.Contracts;
using DeviceApi.Data;
using DeviceApi.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DeviceApi.Services;

public sealed class DeviceRegistrationService(
    DeviceDbContext dbContext,
    TimeProvider timeProvider,
    ILogger<DeviceRegistrationService> logger) : IDeviceRegistrationService
{
    private static readonly Dictionary<string, string> DuplicateMessages = new()
    {
        ["ix_devices_manufacturer_serial_number"] = "A device with this serial number is already registered for this manufacturer.",
        ["ix_device_certificates_thumbprint"] = "This manufacturer certificate is already assigned to another device.",
        ["ix_device_certificates_issuer_serial_number"] = "A certificate with this issuer and serial number is already assigned to another device."
    };

    public async Task<RegistrationResult> RegisterAsync(RegisterDeviceRequest request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var device = CreateDevice(request, now);
        device.Certificates.Add(CreateManufacturerCertificate(request.ManufacturerIdentity!, now));

        dbContext.Devices.Add(device);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } duplicate)
        {
            // The unique indexes, not a pre-check, are the duplicate guard: two concurrent pre-checks can both pass.
            logger.LogWarning("Registration of serial {SerialNumber} rejected: duplicate on {Constraint}", device.SerialNumber, duplicate.ConstraintName);
            return RegistrationResult.Conflict(DuplicateMessageFor(duplicate.ConstraintName));
        }

        logger.LogInformation("Registered device {DeviceId} (serial {SerialNumber})", device.DeviceId, device.SerialNumber);
        return RegistrationResult.Registered(device.ToResponse());
    }

    private static Device CreateDevice(RegisterDeviceRequest request, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),

        HospitalId = request.HospitalId.Trim().ToUpperInvariant(),
        Department = request.Department.Trim().ToUpperInvariant(),

        SerialNumber = request.SerialNumber.Trim(),
        DeviceType = request.DeviceType.Trim(),
        Manufacturer = request.Manufacturer.Trim(),
        Status = DeviceStatus.PendingProvisioning,
        CreatedAt = now,
        UpdatedAt = now
    };

    private static DeviceCertificate CreateManufacturerCertificate(ManufacturerIdentityRequest identity, DateTimeOffset now) => new()
    {
        CertificateId = Guid.CreateVersion7(),
        CertificateType = CertificateType.ManufacturerIdentity,

        Thumbprint = identity.CertificateThumbprint.ToUpperInvariant(),
        SerialNumber = identity.CertificateSerialNumber.ToUpperInvariant(),

        Issuer = identity.Issuer.Trim(),
        Subject = identity.Subject.Trim(),
        Status = CertificateStatus.Active,
        CreatedAt = now
    };

    private static string DuplicateMessageFor(string? constraintName) =>
        constraintName is not null && DuplicateMessages.TryGetValue(constraintName, out var message)
            ? message
            : "This device is already registered.";
}
