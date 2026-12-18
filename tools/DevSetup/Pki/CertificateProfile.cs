namespace DevSetup.Pki;

// What each kind of certificate may do. Everything not listed here is not in the certificate.
public sealed record CertificateProfile(string Description, int ValidDays, IReadOnlyList<string> Extensions)
{
    public static readonly CertificateProfile RootCa = new("root CA", 3650,
    [
        "basicConstraints = critical, CA:TRUE, pathlen:0",
        "keyUsage = critical, keyCertSign, cRLSign",
        "subjectKeyIdentifier = hash"
    ]);

    public static readonly CertificateProfile PumpIdentity = new("pump manufacturer identity (IDevID)", 3650,
    [
        "basicConstraints = critical, CA:FALSE",
        "keyUsage = critical, digitalSignature",
        "extendedKeyUsage = clientAuth",
        "subjectKeyIdentifier = hash",
        "authorityKeyIdentifier = keyid, issuer"
    ]);

    public static CertificateProfile Server(string dnsName) => new("server", 365,
    [
        "basicConstraints = critical, CA:FALSE",
        "keyUsage = critical, digitalSignature",
        "extendedKeyUsage = serverAuth",
        $"subjectAltName = DNS:{dnsName}, IP:127.0.0.1",
        "subjectKeyIdentifier = hash",
        "authorityKeyIdentifier = keyid, issuer"
    ]);

    public static CertificateProfile ServiceClient(string serviceName) => new("service client", 365,
    [
        "basicConstraints = critical, CA:FALSE",
        "keyUsage = critical, digitalSignature",
        "extendedKeyUsage = clientAuth",
        $"subjectAltName = URI:urn:hospital-iot:service:{serviceName}",
        "subjectKeyIdentifier = hash",
        "authorityKeyIdentifier = keyid, issuer"
    ]);

    public const string ExtensionsSection = "extensions";

    public string ToOpenSslConfig() =>
        $"""
        [req]
        distinguished_name = subject

        [subject]

        [{ExtensionsSection}]
        {string.Join(Environment.NewLine, Extensions)}
        """;
}
