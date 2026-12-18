using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using DeviceApi.Contracts;
using DeviceApi.Data;
using DeviceApi.Entities;
using DeviceApi.Pki;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DeviceApi.Services;

public sealed partial class DeviceProvisioningService(
    DeviceDbContext dbContext,
    IManufacturerCertificateValidator manufacturerValidator,
    ICertificateAuthority certificateAuthority,
    TimeProvider timeProvider,
    ILogger<DeviceProvisioningService> logger) : IDeviceProvisioningService
{
    private const string ConcurrentRequestMessage = "Another provisioning request for this device was processed at the same time. Retry the request.";

    public async Task<ProvisioningResult> ProvisionAsync(X509Certificate2 manufacturerCertificate, string csrPem, CancellationToken cancellationToken)
    {
        try
        {
            return await ProvisionCoreAsync(manufacturerCertificate, csrPem, cancellationToken);
        }
        catch (CertificateAuthorityUnavailableException ex)
        {
            logger.LogError("Hospital CA unavailable: {Reason}", ex.Message);
            return ProvisioningResult.Failed(ProvisioningOutcome.CertificateAuthorityUnavailable, "The certificate authority is unavailable. Try again later.");
        }
    }

    private async Task<ProvisioningResult> ProvisionCoreAsync(X509Certificate2 manufacturerCertificate, string csrPem, CancellationToken cancellationToken)
    {
        var certificateCheck = manufacturerValidator.Validate(manufacturerCertificate);
        if (!certificateCheck.IsValid)
        {
            return ProvisioningResult.Failed(ProvisioningOutcome.NotEligible, certificateCheck.FailureReason!);
        }

        var identity = await FindManufacturerIdentityAsync(manufacturerCertificate.Sha256Thumbprint(), cancellationToken);
        if (identity is null)
        {
            logger.LogWarning("Provisioning rejected: certificate {Thumbprint} is not registered", manufacturerCertificate.Sha256Thumbprint());
            return ProvisioningResult.Failed(ProvisioningOutcome.NotEligible, "This manufacturer certificate is not registered to an active device.");
        }

        var device = identity.Device;
        if (!MatchesRegistration(identity, manufacturerCertificate))
        {
            logger.LogWarning("Provisioning rejected for {DeviceId}: certificate details differ from the registration", device.DeviceId);
            return ProvisioningResult.Failed(ProvisioningOutcome.NotEligible, "The certificate does not match the registered manufacturer identity.");
        }

        var csr = CsrValidator.Validate(csrPem, device.DeviceId);
        if (!csr.IsValid)
        {
            var outcome = csr.Problem == CsrProblem.Malformed ? ProvisioningOutcome.InvalidCsr : ProvisioningOutcome.PolicyViolation;
            return ProvisioningResult.Failed(outcome, csr.Message!);
        }

        return device.Status switch
        {
            DeviceStatus.PendingProvisioning => await IssueAsync(device, identity, manufacturerCertificate, csrPem, csr.PublicKeySha256!, cancellationToken),
            DeviceStatus.Provisioned => ReturnExistingCertificate(device, csr.PublicKeySha256!),
            _ => ProvisioningResult.Failed(ProvisioningOutcome.Conflict, $"A device with status {device.Status} cannot be provisioned.")
        };
    }

    private Task<DeviceCertificate?> FindManufacturerIdentityAsync(string thumbprint, CancellationToken cancellationToken) =>
        dbContext.DeviceCertificates
            .Include(c => c.Device)
            .ThenInclude(d => d.Certificates)
            .SingleOrDefaultAsync(c =>
                c.Thumbprint == thumbprint &&
                c.CertificateType == CertificateType.ManufacturerIdentity &&
                c.Status == CertificateStatus.Active,
                cancellationToken);

    private static bool MatchesRegistration(DeviceCertificate registered, X509Certificate2 presented) =>
        string.Equals(registered.SerialNumber, presented.SerialNumber, StringComparison.OrdinalIgnoreCase) &&
        NormalizeName(registered.Issuer) == NormalizeName(presented.Issuer) &&
        NormalizeName(registered.Subject) == NormalizeName(presented.Subject);

    private static string NormalizeName(string distinguishedName) => SeparatorSpacing().Replace(distinguishedName.Trim(), ",");

    [GeneratedRegex(@"\s*,\s*")]
    private static partial Regex SeparatorSpacing();

    private async Task<ProvisioningResult> IssueAsync(
        Device device,
        DeviceCertificate identity,
        X509Certificate2 manufacturerCertificate,
        string csrPem,
        string publicKeySha256,
        CancellationToken cancellationToken)
    {
        var issued = await certificateAuthority.IssueDeviceCertificateAsync(csrPem, device.DeviceId, cancellationToken);
        var now = timeProvider.GetUtcNow();

        var issuedCheck = IssuedCertificateVerifier.Verify(issued.CertificatePem, certificateAuthority.GetCaCertificatePem(), device.DeviceId, now);
        if (!issuedCheck.IsValid)
        {
            logger.LogError("Issued certificate for {DeviceId} failed verification and was discarded: {Reason}", device.DeviceId, issuedCheck.FailureReason);
            return ProvisioningResult.Failed(ProvisioningOutcome.IssuanceFailed, "The issued certificate failed verification. Contact the hospital administrator.");
        }

        identity.ValidFrom = manufacturerCertificate.ValidFromUtc();
        identity.ValidTo = manufacturerCertificate.ValidToUtc();

        var operational = CreateOperationalCertificate(device, issued, publicKeySha256, now);
        // Added explicitly: EF treats an entity with a preset key found only through a navigation as existing, and would UPDATE it.
        dbContext.DeviceCertificates.Add(operational);
        device.Status = DeviceStatus.Provisioned;
        device.UpdatedAt = now;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ProvisioningResult.Failed(ProvisioningOutcome.Conflict, ConcurrentRequestMessage);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return ProvisioningResult.Failed(ProvisioningOutcome.Conflict, ConcurrentRequestMessage);
        }

        logger.LogInformation("Provisioned {DeviceId} with operational certificate {Thumbprint}", device.DeviceId, operational.Thumbprint);
        return ProvisioningResult.Provisioned(ToResponse(device, operational));
    }

    // A retry with the same key gets the certificate already issued, so a lost response never causes a second certificate.
    private ProvisioningResult ReturnExistingCertificate(Device device, string publicKeySha256)
    {
        var active = device.Certificates.SingleOrDefault(c =>
            c.CertificateType == CertificateType.HospitalOperational && c.Status == CertificateStatus.Active);

        if (active?.CertificatePem is null || active.PublicKeySha256 != publicKeySha256)
        {
            return ProvisioningResult.Failed(
                ProvisioningOutcome.Conflict,
                "The device is already provisioned with a different key. Certificate renewal is not supported yet.");
        }

        logger.LogInformation("Returned the existing operational certificate to {DeviceId} (retry)", device.DeviceId);
        return ProvisioningResult.Provisioned(ToResponse(device, active));
    }

    private static DeviceCertificate CreateOperationalCertificate(Device device, IssuedCertificate issued, string publicKeySha256, DateTimeOffset now) => new()
    {
        CertificateId = Guid.CreateVersion7(),
        Device = device,
        CertificateType = CertificateType.HospitalOperational,

        Thumbprint = issued.Thumbprint,
        SerialNumber = issued.SerialNumber,
        Issuer = issued.Issuer,
        Subject = issued.Subject,
        ValidFrom = issued.ValidFrom,
        ValidTo = issued.ValidTo,

        PublicKeySha256 = publicKeySha256,
        CertificatePem = issued.CertificatePem,
        Status = CertificateStatus.Active,
        CreatedAt = now
    };

    private ProvisioningResponse ToResponse(Device device, DeviceCertificate operational) => new(
        device.DeviceId,
        device.Status.ToString(),
        new OperationalCertificateResponse(
            operational.CertificatePem!,
            operational.SerialNumber,
            operational.Thumbprint,
            operational.Subject,
            operational.Issuer,
            operational.ValidFrom,
            operational.ValidTo),
        certificateAuthority.GetCaCertificatePem());
}
