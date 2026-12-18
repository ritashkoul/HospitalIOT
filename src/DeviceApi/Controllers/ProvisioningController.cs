using DeviceApi.Contracts;
using DeviceApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace DeviceApi.Controllers;

/// <summary>Device provisioning, called by pumps over mutual TLS on the device port.</summary>
[ApiController]
[Route("api/provisioning")]
public sealed class ProvisioningController(IDeviceProvisioningService provisioningService) : ControllerBase
{
    /// <summary>Exchange a CSR for the hospital operational certificate.</summary>
    /// <remarks>
    /// The pump authenticates with its manufacturer certificate (mTLS). The device is identified by that
    /// certificate, never by the request body. The CSR must request CN=&lt;DeviceId&gt;.
    /// Retrying with the same key returns the certificate already issued.
    /// </remarks>
    /// <response code="200">The operational certificate and the hospital CA certificate.</response>
    /// <response code="400">The CSR is malformed or its signature is invalid.</response>
    /// <response code="403">No valid client certificate, or it does not belong to an eligible registered device.</response>
    /// <response code="409">Already provisioned with a different key, or a concurrent request won.</response>
    /// <response code="422">The CSR requests the wrong identity or a weak key.</response>
    /// <response code="500">The issued certificate failed verification and was not saved.</response>
    /// <response code="503">The hospital CA is unavailable.</response>
    [HttpPost("certificate")]
    [ProducesResponseType<ProvisioningResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> RequestCertificate(ProvisionCertificateRequest request, CancellationToken cancellationToken)
    {
        var clientCertificate = HttpContext.Connection.ClientCertificate;
        if (clientCertificate is null)
        {
            return Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Client certificate required",
                detail: "Call this endpoint on the device port, presenting the pump's manufacturer certificate.");
        }

        var result = await provisioningService.ProvisionAsync(clientCertificate, request.CsrPem, cancellationToken);

        return result.Outcome switch
        {
            ProvisioningOutcome.Provisioned => Ok(result.Response),
            ProvisioningOutcome.NotEligible => Problem(statusCode: StatusCodes.Status403Forbidden, title: "Device not eligible", detail: result.Message),
            ProvisioningOutcome.InvalidCsr => Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid CSR", detail: result.Message),
            ProvisioningOutcome.PolicyViolation => Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: "CSR violates certificate policy", detail: result.Message),
            ProvisioningOutcome.Conflict => Problem(statusCode: StatusCodes.Status409Conflict, title: "Provisioning conflict", detail: result.Message),
            ProvisioningOutcome.IssuanceFailed => Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Certificate issuance failed", detail: result.Message),
            _ => Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Certificate authority unavailable", detail: result.Message)
        };
    }
}
