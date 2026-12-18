using DeviceApi.Contracts;
using DeviceApi.Data;
using DeviceApi.Entities;
using Microsoft.EntityFrameworkCore;

namespace DeviceApi.Services;

public sealed class DeviceQueryService(DeviceDbContext dbContext) : IDeviceQueryService
{
    public async Task<DeviceResponse?> GetByDeviceIdAsync(string deviceId, CancellationToken cancellationToken)
    {
        var device = await dbContext.Devices
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.DeviceId == deviceId, cancellationToken);

        return device?.ToResponse();
    }

    public async Task<PagedResponse<DeviceSummaryResponse>> ListAsync(DeviceListQuery query, CancellationToken cancellationToken)
    {
        var devices = ApplyFilters(dbContext.Devices.AsNoTracking(), query);

        var totalCount = await devices.CountAsync(cancellationToken);

        // Id breaks ties between equal timestamps, so a device never appears on two pages.
        var page = await devices
            .OrderBy(d => d.CreatedAt)
            .ThenBy(d => d.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);

        return new PagedResponse<DeviceSummaryResponse>(
            page.Select(d => d.ToSummary()).ToList(),
            query.Page,
            query.PageSize,
            totalCount,
            totalPages);
    }

    public async Task<DeviceCertificatesResponse?> GetCertificatesAsync(string deviceId, CancellationToken cancellationToken)
    {
        var device = await dbContext.Devices
            .AsNoTracking()
            .Include(d => d.Certificates)
            .FirstOrDefaultAsync(d => d.DeviceId == deviceId, cancellationToken);

        if (device is null)
        {
            return null;
        }

        var certificates = device.Certificates
            .OrderBy(c => c.CreatedAt)
            .Select(c => c.ToResponse())
            .ToList();

        return new DeviceCertificatesResponse(device.DeviceId, certificates);
    }

    private static IQueryable<Device> ApplyFilters(IQueryable<Device> devices, DeviceListQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.HospitalId))
        {
            var hospitalId = query.HospitalId.Trim().ToUpperInvariant();
            devices = devices.Where(d => d.HospitalId == hospitalId);
        }

        if (!string.IsNullOrWhiteSpace(query.Department))
        {
            var department = query.Department.Trim().ToUpperInvariant();
            devices = devices.Where(d => d.Department == department);
        }

        if (query.Status is not null)
        {
            devices = devices.Where(d => d.Status == query.Status);
        }

        return devices;
    }
}
