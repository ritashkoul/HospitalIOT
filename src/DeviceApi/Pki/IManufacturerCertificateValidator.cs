using System.Security.Cryptography.X509Certificates;

namespace DeviceApi.Pki;

public interface IManufacturerCertificateValidator
{
    CertificateCheck Validate(X509Certificate2 certificate);
}
