using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography.X509Certificates;

namespace PumpSimulator;

public sealed record OperationalCertificate(
    string CertificatePem,
    string SerialNumber,
    string Thumbprint,
    string Subject,
    string Issuer,
    DateTimeOffset? ValidFrom,
    DateTimeOffset? ValidTo);

public sealed record ProvisioningResponse(
    string DeviceId,
    string Status,
    OperationalCertificate OperationalCertificate,
    string HospitalCaCertificatePem);

public sealed record ProblemDetails(string? Title, string? Detail);

public sealed record ProvisioningReply(HttpStatusCode StatusCode, ProvisioningResponse? Response, ProblemDetails? Problem);

public sealed class ProvisioningClient : IDisposable
{
    private readonly HttpClient m_HttpClient;

    public ProvisioningClient(Uri apiAddress, X509Certificate2 manufacturerIdentity)
    {
        var handler = new SocketsHttpHandler();
        handler.SslOptions.ClientCertificates = [manufacturerIdentity];
        handler.SslOptions.LocalCertificateSelectionCallback = (_, _, _, _, _) => manufacturerIdentity;

        m_HttpClient = new HttpClient(handler) { BaseAddress = apiAddress, Timeout = TimeSpan.FromSeconds(30) };
    }

    public async Task<ProvisioningReply> RequestCertificateAsync(string csrPem)
    {
        using var response = await m_HttpClient.PostAsJsonAsync("api/provisioning/certificate", new { csrPem });

        return response.IsSuccessStatusCode
            ? new(response.StatusCode, await response.Content.ReadFromJsonAsync<ProvisioningResponse>(), null)
            : new(response.StatusCode, null, await ReadProblemAsync(response));
    }

    private static async Task<ProblemDetails?> ReadProblemAsync(HttpResponseMessage response)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ProblemDetails>();
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or NotSupportedException)
        {
            return null;
        }
    }

    public void Dispose() => m_HttpClient.Dispose();
}
