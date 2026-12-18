using System.Security.Cryptography.X509Certificates;

namespace DeviceApi.Services;

public interface IDeviceProvisioningService
{
    Task<ProvisioningResult> ProvisionAsync(X509Certificate2 manufacturerCertificate, string csrPem, CancellationToken cancellationToken);
}
