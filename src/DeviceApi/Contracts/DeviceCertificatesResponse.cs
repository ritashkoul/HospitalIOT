namespace DeviceApi.Contracts;

public sealed record DeviceCertificatesResponse(
    string DeviceId,
    IReadOnlyList<DeviceCertificateResponse> Certificates);

public sealed record DeviceCertificateResponse(
    string CertificateType,
    string Thumbprint,
    string SerialNumber,
    string Issuer,
    string Subject,
    DateTimeOffset? ValidFrom,
    DateTimeOffset? ValidTo,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? RevokedAt);
