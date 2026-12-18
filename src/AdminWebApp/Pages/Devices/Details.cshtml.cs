using AdminWebApp.Models;
using AdminWebApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AdminWebApp.Pages.Devices;

public sealed class DetailsModel(IDeviceApiClient deviceApi) : PageModel
{
    public DeviceDetails Device { get; private set; } = null!;

    public IReadOnlyList<DeviceCertificate> Certificates { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string deviceId, CancellationToken cancellationToken)
    {
        var device = await deviceApi.GetAsync(deviceId, cancellationToken);
        if (device is null)
        {
            return NotFound();
        }

        Device = device;
        Certificates = (await deviceApi.GetCertificatesAsync(deviceId, cancellationToken))?.Certificates ?? [];
        return Page();
    }
}
