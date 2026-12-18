using DeviceApi.Contracts;

namespace DeviceApi.Services;

public interface IDeviceRegistrationService
{
    Task<RegistrationResult> RegisterAsync(RegisterDeviceRequest request, CancellationToken cancellationToken);
}
