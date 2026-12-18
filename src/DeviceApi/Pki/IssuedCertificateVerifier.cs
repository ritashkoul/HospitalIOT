using System.Security.Cryptography.X509Certificates;

namespace DeviceApi.Pki;

public static class IssuedCertificateVerifier
{
    private const string ClientAuthenticationOid = "1.3.6.1.5.5.7.3.2";

    public static CertificateCheck Verify(string certificatePem, string caCertificatePem, string expectedDeviceId, DateTimeOffset now)
    {
        using var certificate = X509Certificate2.CreateFromPem(certificatePem);
        using var hospitalCa = X509Certificate2.CreateFromPem(caCertificatePem);

        if (certificate.Subject != $"CN={expectedDeviceId}")
        {
            return CertificateCheck.Invalid($"Subject is '{certificate.Subject}', expected 'CN={expectedDeviceId}'.");
        }

        if (certificate.Extensions.OfType<X509BasicConstraintsExtension>().Any(e => e.CertificateAuthority))
        {
            return CertificateCheck.Invalid("The certificate is a CA certificate.");
        }

        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(hospitalCa);
        chain.ChainPolicy.ApplicationPolicy.Add(new(ClientAuthenticationOid));
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.VerificationTime = now.LocalDateTime;

        if (chain.Build(certificate))
        {
            return CertificateCheck.Valid();
        }

        var problems = chain.ChainStatus.Select(s => s.Status.ToString()).Distinct();
        return CertificateCheck.Invalid($"Does not chain to the hospital CA ({string.Join(", ", problems)}).");
    }
}
