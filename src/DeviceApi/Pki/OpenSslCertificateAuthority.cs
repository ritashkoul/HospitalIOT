using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Options;

namespace DeviceApi.Pki;

public sealed class OpenSslCertificateAuthority(
    IOptions<HospitalCaOptions> options,
    ILogger<OpenSslCertificateAuthority> logger) : ICertificateAuthority
{
    private const string PassphraseVariable = "HOSPITAL_CA_KEY_PASSPHRASE";
    private static readonly TimeSpan OpenSslTimeout = TimeSpan.FromSeconds(15);

    private readonly HospitalCaOptions m_Options = options.Value;

    public async Task<IssuedCertificate> IssueDeviceCertificateAsync(string csrPem, string deviceId, CancellationToken cancellationToken)
    {
        EnsureConfigured();

        var workFolder = Directory.CreateTempSubdirectory("hospital-ca-");
        try
        {
            var csrPath = Path.Combine(workFolder.FullName, "request.csr");
            var profilePath = Path.Combine(workFolder.FullName, "profile.cnf");
            var certificatePath = Path.Combine(workFolder.FullName, "certificate.crt");

            await File.WriteAllTextAsync(csrPath, csrPem, cancellationToken);
            await File.WriteAllTextAsync(profilePath, DeviceProfile(deviceId), cancellationToken);

            await RunOpenSslAsync(
            [
                "x509", "-req",
                "-in", csrPath,
                "-CA", m_Options.CertificatePath,
                "-CAkey", m_Options.KeyPath,
                "-passin", $"env:{PassphraseVariable}",
                "-set_serial", $"0x{NewSerialNumber()}",
                "-days", m_Options.CertificateValidityDays.ToString(),
                "-sha256",
                "-subj", $"/CN={deviceId}",
                "-extfile", profilePath,
                "-out", certificatePath
            ], cancellationToken);

            var certificatePem = await File.ReadAllTextAsync(certificatePath, cancellationToken);
            logger.LogInformation("Hospital CA issued an operational certificate for {DeviceId}", deviceId);
            return Describe(certificatePem);
        }
        finally
        {
            workFolder.Delete(recursive: true);
        }
    }

    public string GetCaCertificatePem()
    {
        EnsureFileExists(m_Options.CertificatePath);
        return File.ReadAllText(m_Options.CertificatePath);
    }

    // The CSR's own subject and extensions are ignored: the hospital decides what a device certificate contains.
    private static string DeviceProfile(string deviceId) => $"""
        basicConstraints = critical, CA:FALSE
        keyUsage = critical, digitalSignature
        extendedKeyUsage = clientAuth
        subjectAltName = URI:urn:hospital-iot:device:{deviceId}
        subjectKeyIdentifier = hash
        authorityKeyIdentifier = keyid, issuer
        """;

    private static string NewSerialNumber()
    {
        var serial = RandomNumberGenerator.GetBytes(16);
        serial[0] &= 0x7F;
        return Convert.ToHexString(serial);
    }

    private static IssuedCertificate Describe(string certificatePem)
    {
        using var certificate = X509Certificate2.CreateFromPem(certificatePem);

        return new IssuedCertificate(
            certificatePem,
            certificate.Sha256Thumbprint(),
            certificate.SerialNumber,
            certificate.Subject,
            certificate.Issuer,
            certificate.ValidFromUtc(),
            certificate.ValidToUtc());
    }

    private void EnsureConfigured()
    {
        if (string.IsNullOrEmpty(m_Options.KeyPassphrase))
        {
            throw new CertificateAuthorityUnavailableException("The hospital CA key passphrase is not configured (HospitalCa:KeyPassphrase).");
        }

        EnsureFileExists(m_Options.CertificatePath);
        EnsureFileExists(m_Options.KeyPath);
    }

    private static void EnsureFileExists(string path)
    {
        if (!File.Exists(path))
        {
            throw new CertificateAuthorityUnavailableException($"Hospital CA file not found: {path}");
        }
    }

    private async Task RunOpenSslAsync(IEnumerable<string> arguments, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(m_Options.OpenSslPath)
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }
        // Passed through the environment so the passphrase never appears in a process command line.
        startInfo.Environment[PassphraseVariable] = m_Options.KeyPassphrase;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(OpenSslTimeout);

        using var process = StartProcess(startInfo);
        var errorOutput = process.StandardError.ReadToEndAsync(timeout.Token);
        var standardOutput = process.StandardOutput.ReadToEndAsync(timeout.Token);

        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            process.Kill(entireProcessTree: true);
            throw new CertificateAuthorityUnavailableException("OpenSSL did not finish in time.");
        }

        await standardOutput;
        if (process.ExitCode != 0)
        {
            logger.LogError("OpenSSL failed with exit code {ExitCode}: {Error}", process.ExitCode, await errorOutput);
            throw new CertificateAuthorityUnavailableException("The hospital CA could not sign the certificate.");
        }
    }

    private static Process StartProcess(ProcessStartInfo startInfo)
    {
        try
        {
            return Process.Start(startInfo)
                ?? throw new CertificateAuthorityUnavailableException("OpenSSL could not be started.");
        }
        catch (Win32Exception ex)
        {
            throw new CertificateAuthorityUnavailableException($"OpenSSL was not found at '{startInfo.FileName}'.", ex);
        }
    }
}
