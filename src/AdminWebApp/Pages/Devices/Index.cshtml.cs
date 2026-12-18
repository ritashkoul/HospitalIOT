using AdminWebApp.Models;
using AdminWebApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AdminWebApp.Pages.Devices;

public sealed class IndexModel(IDeviceApiClient deviceApi) : PageModel
{
    public static readonly string[] Statuses = ["PendingProvisioning", "Provisioned"];

    [BindProperty(SupportsGet = true)] public string? HospitalId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Department { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(Name = "page", SupportsGet = true)] public int CurrentPage { get; set; } = 1;

    public PagedResult<DeviceSummary> Devices { get; private set; } = new([], 1, 20, 0, 0);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        CurrentPage = Math.Max(CurrentPage, 1);
        Devices = await deviceApi.ListAsync(new DeviceFilter(HospitalId, Department, Status, CurrentPage), cancellationToken);
    }
}
