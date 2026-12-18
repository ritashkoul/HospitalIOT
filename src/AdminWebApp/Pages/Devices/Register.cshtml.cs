using AdminWebApp.Models;
using AdminWebApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AdminWebApp.Pages.Devices;

public sealed class RegisterModel(IDeviceApiClient deviceApi) : PageModel
{
    [BindProperty] public RegisterDeviceForm Form { get; set; } = new();

    public string? ErrorMessage { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var outcome = await deviceApi.RegisterAsync(Form, cancellationToken);

        if (outcome.IsSuccess)
        {
            TempData["Message"] = $"{outcome.Device!.DeviceId} registered. Status: {outcome.Device.Status}.";
            return RedirectToPage("Details", new { deviceId = outcome.Device.DeviceId });
        }

        ErrorMessage = outcome.ErrorMessage;
        foreach (var (field, messages) in outcome.FieldErrors)
        {
            foreach (var text in messages)
            {
                ModelState.AddModelError($"{nameof(Form)}.{field}", text);
            }
        }

        return Page();
    }
}
