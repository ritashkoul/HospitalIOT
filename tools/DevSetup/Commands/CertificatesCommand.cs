using DevSetup.Infrastructure;
using DevSetup.Pki;

namespace DevSetup.Commands;

public sealed class CertificatesCommand : ICommand
{
    public const string HospitalCaPassphraseSecret = "HospitalCa:KeyPassphrase";

    public string Name => "certificates";
    public string Usage => "certificates";
    public string Summary => "Create both CAs and the MQTT broker, worker and monitor certificates. Skips what exists.";

    public async Task<int> RunAsync(CommandLine commandLine, SetupContext context)
    {
        ConsoleUi.Heading("Certificate authorities");
        await EnsureCaAsync(context, CertificateAuthority.Manufacturer);
        await EnsureCaAsync(context, CertificateAuthority.Hospital);

        ConsoleUi.Heading("Service certificates (signed by the hospital CA)");
        await EnsureServiceAsync(context, RepositoryLayout.DefaultMqttBroker, commonName: "localhost", CertificateProfile.Server("localhost"));
        await EnsureServiceAsync(context, RepositoryLayout.DefaultTelemetryWorker, RepositoryLayout.DefaultTelemetryWorker,
            CertificateProfile.ServiceClient(RepositoryLayout.DefaultTelemetryWorker));
        await EnsureServiceAsync(context, RepositoryLayout.DefaultTelemetryMonitor, RepositoryLayout.DefaultTelemetryMonitor,
            CertificateProfile.ServiceClient(RepositoryLayout.DefaultTelemetryMonitor));

        await StoreHospitalPassphraseAsync(context);
        return 0;
    }

    private static async Task EnsureCaAsync(SetupContext context, CertificateAuthority authority)
    {
        if (context.Files.CaExists(authority))
        {
            ConsoleUi.Skipped($"{authority.CommonName} already exists");
            return;
        }

        await context.Certificates.CreateRootCaAsync(authority);
        ConsoleUi.Ok($"{authority.CommonName} created in {context.Files.CaFolder(authority)}");
    }

    private static async Task EnsureServiceAsync(SetupContext context, string name, string commonName, CertificateProfile profile)
    {
        if (File.Exists(context.Files.ServiceCertificate(name)))
        {
            ConsoleUi.Skipped($"{name} already exists");
            return;
        }

        var certificate = await context.Certificates.IssueAsync(
            CertificateAuthority.Hospital, commonName, profile, context.Files.ServiceFolder(name), name);
        ConsoleUi.Ok($"{name} ({profile.Description}, CN={commonName}) created: {certificate}");
    }

    // The Device API signs pump certificates with the hospital CA, so it needs the passphrase too.
    private static async Task StoreHospitalPassphraseAsync(SetupContext context)
    {
        ConsoleUi.Heading("Device API secret");

        if (!context.Layout.IsDefaultOutput)
        {
            ConsoleUi.Skipped("custom --out folder: the Device API's secret is left unchanged");
            return;
        }

        if (!context.Passphrases.Known.TryGetValue(CertificateAuthority.Hospital, out var passphrase))
        {
            var keys = await UserSecrets.ListKeysAsync(context.Layout.DeviceApiProject);
            if (keys.Contains(HospitalCaPassphraseSecret))
            {
                ConsoleUi.Skipped($"{HospitalCaPassphraseSecret} is already set");
                return;
            }

            passphrase = await context.Passphrases.GetExistingAsync(CertificateAuthority.Hospital);
        }

        await UserSecrets.SetAsync(context.Layout.DeviceApiProject, new Dictionary<string, string> { [HospitalCaPassphraseSecret] = passphrase });
        ConsoleUi.Ok($"{HospitalCaPassphraseSecret} saved to the Device API's user-secrets");
    }
}
