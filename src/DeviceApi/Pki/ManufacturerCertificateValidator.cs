using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Options;

namespace DeviceApi.Pki;

public sealed class ManufacturerCertificateValidator : IManufacturerCertificateValidator, IDisposable
{
    private const string ClientAuthenticationOid = "1.3.6.1.5.5.7.3.2";

    private readonly X509Certificate2 m_ManufacturerRoot;
    private readonly TimeProvider m_TimeProvider;
    private readonly ILogger m_Logger;

    public ManufacturerCertificateValidator(
        IOptions<ManufacturerCaOptions> options,
        TimeProvider timeProvider,
        ILogger<ManufacturerCertificateValidator> logger)
    {
        m_ManufacturerRoot = X509CertificateLoader.LoadCertificateFromFile(options.Value.CertificatePath);
        m_TimeProvider = timeProvider;
        m_Logger = logger;
    }

    public CertificateCheck Validate(X509Certificate2 certificate)
    {
        var check = Check(certificate);

        if (!check.IsValid)
        {
            m_Logger.LogWarning("Rejected client certificate {Subject}: {Reason}", certificate.Subject, check.FailureReason);
        }

        return check;
    }

    private CertificateCheck Check(X509Certificate2 certificate)
    {
        if (certificate.Extensions.OfType<X509BasicConstraintsExtension>().Any(e => e.CertificateAuthority))
        {
            return CertificateCheck.Invalid("A CA certificate cannot identify a device.");
        }

        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(m_ManufacturerRoot);
        chain.ChainPolicy.ApplicationPolicy.Add(new(ClientAuthenticationOid));
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.VerificationTime = m_TimeProvider.GetLocalNow().DateTime;

        if (chain.Build(certificate))
        {
            return CertificateCheck.Valid();
        }

        var problems = chain.ChainStatus.Select(s => s.Status.ToString()).Distinct();
        return CertificateCheck.Invalid($"Not a valid manufacturer certificate ({string.Join(", ", problems)}).");
    }

    public void Dispose() => m_ManufacturerRoot.Dispose();
}
