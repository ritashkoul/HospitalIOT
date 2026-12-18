using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using MQTTnet;
using MQTTnet.Formatter;

namespace TelemetryWorker.Mqtt;

public static class MqttConnectionOptionsFactory
{
    private const string ServerAuthenticationOid = "1.3.6.1.5.5.7.3.1";

    public static MqttClientOptions Create(MqttOptions options, X509Certificate2 hospitalCa, X509Certificate2 clientCertificate) =>
        new MqttClientOptionsBuilder()
            .WithTcpServer(options.Host, options.Port)
            .WithClientId(options.ClientId)
            .WithProtocolVersion(MqttProtocolVersion.V500)
            .WithCleanStart()
            .WithTlsOptions(tls => tls
                .UseTls()
                .WithSslProtocols(SslProtocols.Tls12 | SslProtocols.Tls13)
                .WithClientCertificates(new X509Certificate2Collection(clientCertificate))
                .WithCertificateValidationHandler(args => IsHospitalBroker(args.Certificate, args.SslPolicyErrors, hospitalCa)))
            .Build();

    public static X509Certificate2 LoadClientCertificate(MqttOptions options)
    {
        using var fromPem = X509Certificate2.CreateFromPemFile(options.ClientCertificatePath, options.ClientKeyPath);
        // Windows TLS cannot use an in-memory key, so the certificate is re-imported to give the key a key store.
        return X509CertificateLoader.LoadPkcs12(fromPem.Export(X509ContentType.Pkcs12), password: null);
    }

    // Only a broker certificate issued by the hospital CA, for the address we connected to, is accepted.
    private static bool IsHospitalBroker(X509Certificate? brokerCertificate, SslPolicyErrors errors, X509Certificate2 hospitalCa)
    {
        if (brokerCertificate is null || errors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch))
        {
            return false;
        }

        using var certificate = X509CertificateLoader.LoadCertificate(brokerCertificate.GetRawCertData());
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(hospitalCa);
        chain.ChainPolicy.ApplicationPolicy.Add(new(ServerAuthenticationOid));
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;

        return chain.Build(certificate);
    }
}
