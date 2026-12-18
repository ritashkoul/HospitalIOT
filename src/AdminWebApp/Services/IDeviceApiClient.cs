using AdminWebApp.Models;

namespace AdminWebApp.Services;

public interface IDeviceApiClient
{
    Task<PagedResult<DeviceSummary>> ListAsync(DeviceFilter filter, CancellationToken cancellationToken);

    Task<DeviceDetails?> GetAsync(string deviceId, CancellationToken cancellationToken);

    Task<DeviceCertificates?> GetCertificatesAsync(string deviceId, CancellationToken cancellationToken);

    Task<RegistrationOutcome> RegisterAsync(RegisterDeviceForm form, CancellationToken cancellationToken);
}
