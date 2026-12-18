using System.ComponentModel.DataAnnotations;
using DeviceApi.Contracts;
using DeviceApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace DeviceApi.Controllers;

/// <summary>Device registration, called by the Hospital Admin Web App. No authentication yet (development only).</summary>
[ApiController]
[Route("api/devices")]
public sealed class DevicesController(
    IDeviceRegistrationService registrationService,
    IDeviceQueryService queryService) : ControllerBase
{
    private const string DeviceIdFormatMessage = "A device id looks like DEVICE-1001.";

    /// <summary>Register a new medical device.</summary>
    /// <remarks>
    /// Inserts the device (status PendingProvisioning) and its manufacturer certificate identity in one transaction.
    /// The server generates the DeviceId. Only public certificate data is accepted, never a private key.
    /// </remarks>
    /// <response code="201">Device registered. The Location header points to the new device.</response>
    /// <response code="400">Missing or invalid fields.</response>
    /// <response code="409">Serial number (per manufacturer) or manufacturer certificate already registered.</response>
    [HttpPost]
    [ProducesResponseType<DeviceResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterDeviceRequest request, CancellationToken cancellationToken)
    {
        var result = await registrationService.RegisterAsync(request, cancellationToken);

        if (!result.IsSuccess)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Device already registered",
                detail: result.ConflictMessage);
        }

        return CreatedAtAction(nameof(GetById), new { deviceId = result.Device!.DeviceId }, result.Device);
    }

    /// <summary>Get one device's details and lifecycle status.</summary>
    /// <param name="deviceId">The public device id, e.g. DEVICE-1001.</param>
    /// <response code="200">The device.</response>
    /// <response code="400">The id is not in the DEVICE-1001 format.</response>
    /// <response code="404">No device with this id.</response>
    [HttpGet("{deviceId}")]
    [ProducesResponseType<DeviceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [RegularExpression(ValidationPatterns.DeviceId, ErrorMessage = DeviceIdFormatMessage)] string deviceId,
        CancellationToken cancellationToken)
    {
        var device = await queryService.GetByDeviceIdAsync(deviceId, cancellationToken);

        return device is null ? NotFound() : Ok(device);
    }

    /// <summary>List registered devices, one page at a time.</summary>
    /// <remarks>Optional filters: hospitalId, department, status. pageSize is 1 to 100 (default 20).</remarks>
    /// <response code="200">One page of devices with paging information.</response>
    /// <response code="400">Invalid page, pageSize or status.</response>
    [HttpGet]
    [ProducesResponseType<PagedResponse<DeviceSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List([FromQuery] DeviceListQuery query, CancellationToken cancellationToken)
    {
        var page = await queryService.ListAsync(query, cancellationToken);

        return Ok(page);
    }

    /// <summary>Get the certificate metadata recorded for a device.</summary>
    /// <param name="deviceId">The public device id, e.g. DEVICE-1001.</param>
    /// <response code="200">The device's certificates, oldest first.</response>
    /// <response code="400">The id is not in the DEVICE-1001 format.</response>
    /// <response code="404">No device with this id.</response>
    [HttpGet("{deviceId}/certificates")]
    [ProducesResponseType<DeviceCertificatesResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCertificates(
        [RegularExpression(ValidationPatterns.DeviceId, ErrorMessage = DeviceIdFormatMessage)] string deviceId,
        CancellationToken cancellationToken)
    {
        var certificates = await queryService.GetCertificatesAsync(deviceId, cancellationToken);

        return certificates is null ? NotFound() : Ok(certificates);
    }
}
