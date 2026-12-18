namespace DeviceApi.Pki;

public sealed record IssuedCertificate(
    string CertificatePem,
    string Thumbprint,
    string SerialNumber,
    string Subject,
    string Issuer,
    DateTimeOffset ValidFrom,
    DateTimeOffset ValidTo);
