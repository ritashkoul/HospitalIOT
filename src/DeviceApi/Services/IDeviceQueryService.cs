using DeviceApi.Contracts;

namespace DeviceApi.Services;

public interface IDeviceQueryService
{
    Task<DeviceResponse?> GetByDeviceIdAsync(string deviceId, CancellationToken cancellationToken);

    Task<PagedResponse<DeviceSummaryResponse>> ListAsync(DeviceListQuery query, CancellationToken cancellationToken);

    Task<DeviceCertificatesResponse?> GetCertificatesAsync(string deviceId, CancellationToken cancellationToken);
}
