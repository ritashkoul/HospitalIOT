using System.Net;
using System.Text.Json;
using AdminWebApp.Models;
using Microsoft.AspNetCore.WebUtilities;

namespace AdminWebApp.Services;

public sealed class DeviceApiClient(HttpClient httpClient) : IDeviceApiClient
{
    private static readonly IReadOnlyDictionary<string, string[]> NoFieldErrors = new Dictionary<string, string[]>();

    public async Task<PagedResult<DeviceSummary>> ListAsync(DeviceFilter filter, CancellationToken cancellationToken)
    {
        var query = new Dictionary<string, string?>
        {
            ["hospitalId"] = filter.HospitalId,
            ["department"] = filter.Department,
            ["status"] = filter.Status,
            ["page"] = filter.Page.ToString()
        };
        var url = QueryHelpers.AddQueryString("api/devices", query.Where(q => !string.IsNullOrWhiteSpace(q.Value)));

        return await httpClient.GetFromJsonAsync<PagedResult<DeviceSummary>>(url, cancellationToken)
            ?? throw new InvalidOperationException("The Device API returned an empty device list.");
    }

    public Task<DeviceDetails?> GetAsync(string deviceId, CancellationToken cancellationToken) =>
        GetOrNullAsync<DeviceDetails>($"api/devices/{Uri.EscapeDataString(deviceId)}", cancellationToken);

    public Task<DeviceCertificates?> GetCertificatesAsync(string deviceId, CancellationToken cancellationToken) =>
        GetOrNullAsync<DeviceCertificates>($"api/devices/{Uri.EscapeDataString(deviceId)}/certificates", cancellationToken);

    public async Task<RegistrationOutcome> RegisterAsync(RegisterDeviceForm form, CancellationToken cancellationToken)
    {
        var body = new
        {
            form.SerialNumber,
            form.DeviceType,
            form.Manufacturer,
            form.HospitalId,
            form.Department,
            ManufacturerIdentity = new
            {
                form.CertificateThumbprint,
                form.CertificateSerialNumber,
                form.Issuer,
                form.Subject
            }
        };

        using var response = await httpClient.PostAsJsonAsync("api/devices", body, cancellationToken);

        return response.StatusCode switch
        {
            HttpStatusCode.Created => new RegistrationOutcome(
                await response.Content.ReadFromJsonAsync<DeviceDetails>(cancellationToken), null, NoFieldErrors),
            HttpStatusCode.BadRequest => new RegistrationOutcome(
                null, "Please correct the highlighted fields.", await ReadFieldErrorsAsync(response, cancellationToken)),
            HttpStatusCode.Conflict => new RegistrationOutcome(
                null, await ReadProblemDetailAsync(response, cancellationToken), NoFieldErrors),
            _ => throw new HttpRequestException($"The Device API returned {(int)response.StatusCode}.", null, response.StatusCode)
        };
    }

    private async Task<T?> GetOrNullAsync<T>(string url, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(url, cancellationToken);

        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            return default;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
    }

    // The API reports nested fields as "ManufacturerIdentity.Issuer"; the form has them flat as "Issuer".
    private static async Task<IReadOnlyDictionary<string, string[]>> ReadFieldErrorsAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);

        if (!problem.RootElement.TryGetProperty("errors", out var errors))
        {
            return NoFieldErrors;
        }

        return errors.EnumerateObject().ToDictionary(
            field => field.Name.Replace("ManufacturerIdentity.", string.Empty),
            field => field.Value.EnumerateArray().Select(message => message.GetString() ?? string.Empty).ToArray());
    }

    private static async Task<string> ReadProblemDetailAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);

        return problem.RootElement.TryGetProperty("detail", out var detail)
            ? detail.GetString() ?? "The device is already registered."
            : "The device is already registered.";
    }
}
