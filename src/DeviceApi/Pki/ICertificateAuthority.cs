namespace DeviceApi.Pki;

public interface ICertificateAuthority
{
    Task<IssuedCertificate> IssueDeviceCertificateAsync(string csrPem, string deviceId, CancellationToken cancellationToken);

    string GetCaCertificatePem();
}
