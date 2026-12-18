using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace DeviceApi.Pki;

public static class CertificateExtensions
{
    public static string Sha256Thumbprint(this X509Certificate2 certificate) =>
        certificate.GetCertHashString(HashAlgorithmName.SHA256);

    public static DateTimeOffset ValidFromUtc(this X509Certificate2 certificate) =>
        new DateTimeOffset(certificate.NotBefore).ToUniversalTime();

    public static DateTimeOffset ValidToUtc(this X509Certificate2 certificate) =>
        new DateTimeOffset(certificate.NotAfter).ToUniversalTime();
}
