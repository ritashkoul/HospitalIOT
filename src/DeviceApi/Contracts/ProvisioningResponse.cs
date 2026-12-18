namespace DeviceApi.Contracts;

public sealed record ProvisioningResponse(
    string DeviceId,
    string Status,
    OperationalCertificateResponse OperationalCertificate,
    string HospitalCaCertificatePem);

public sealed record OperationalCertificateResponse(
    string CertificatePem,
    string SerialNumber,
    string Thumbprint,
    string Subject,
    string Issuer,
    DateTimeOffset? ValidFrom,
    DateTimeOffset? ValidTo);
