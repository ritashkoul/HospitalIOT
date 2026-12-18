using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AdminWebApp.Pages;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public sealed class ErrorModel : PageModel
{
    public bool DeviceApiUnavailable { get; private set; }

    public void OnGet()
    {
        var exception = HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error;
        DeviceApiUnavailable = exception is HttpRequestException or TaskCanceledException;

        if (DeviceApiUnavailable)
        {
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        }
    }
}
