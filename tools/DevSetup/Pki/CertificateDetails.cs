using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace DevSetup.Pki;

public sealed record CertificateDetails(
    string Subject,
    string Issuer,
    string SerialNumber,
    string Thumbprint,
    DateTimeOffset ValidFrom,
    DateTimeOffset ValidTo,
    bool IsCertificateAuthority,
    IReadOnlyList<string> Usages,
    IReadOnlyList<string> AlternativeNames)
{
    public static CertificateDetails FromFile(string path)
    {
        using var certificate = X509CertificateLoader.LoadCertificateFromFile(path);

        return new CertificateDetails(
            certificate.Subject,
            certificate.Issuer,
            certificate.SerialNumber,
            certificate.GetCertHashString(HashAlgorithmName.SHA256),
            new DateTimeOffset(certificate.NotBefore).ToUniversalTime(),
            new DateTimeOffset(certificate.NotAfter).ToUniversalTime(),
            certificate.Extensions.OfType<X509BasicConstraintsExtension>().Any(e => e.CertificateAuthority),
            ReadUsages(certificate),
            certificate.Extensions.OfType<X509SubjectAlternativeNameExtension>()
                .SelectMany(e => e.EnumerateDnsNames().Concat(e.EnumerateIPAddresses().Select(ip => ip.ToString())))
                .ToList());
    }

    private static List<string> ReadUsages(X509Certificate2 certificate)
    {
        var usages = certificate.Extensions.OfType<X509KeyUsageExtension>()
            .Select(e => e.KeyUsages.ToString())
            .ToList();

        usages.AddRange(certificate.Extensions.OfType<X509EnhancedKeyUsageExtension>()
            .SelectMany(e => e.EnhancedKeyUsages.Cast<Oid>())
            .Select(oid => oid.FriendlyName ?? oid.Value ?? "unknown"));

        return usages;
    }
}
