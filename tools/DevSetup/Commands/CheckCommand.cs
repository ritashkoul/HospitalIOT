using DevSetup.Infrastructure;
using DevSetup.Pki;

namespace DevSetup.Commands;

public sealed class CheckCommand : ICommand
{
    public string Name => "check";
    public string Usage => "check";
    public string Summary => "Check prerequisites, certificates and secrets, and say what is missing.";

    public async Task<int> RunAsync(CommandLine commandLine, SetupContext context) =>
        await CheckPrerequisitesAsync() & await CheckSetupAsync(context) ? 0 : 1;

    public async Task<bool> CheckPrerequisitesAsync()
    {
        ConsoleUi.Heading("Prerequisites");
        var ready = true;

        var openSsl = OpenSsl.Locate();
        ready &= Report(openSsl is not null, $"OpenSSL: {openSsl}", "OpenSSL not found. Install Git for Windows (winget install Git.Git).");
        ready &= Report(await Network.IsListeningAsync(5432), "PostgreSQL is listening on localhost:5432",
            "PostgreSQL is not reachable on localhost:5432. Install it (https://www.postgresql.org/download/windows/) and start its service.");
        ready &= Report((await ProcessRunner.RunAsync("dotnet", ["ef", "--version"])).Succeeded, "dotnet-ef is installed",
            "dotnet-ef is missing. Run: dotnet tool install --global dotnet-ef");
        ready &= Report((await ProcessRunner.RunAsync("dotnet", ["dev-certs", "https", "--check", "--trust"])).Succeeded,
            "The HTTPS development certificate is trusted",
            "The HTTPS development certificate is missing or not trusted. Run: dotnet dev-certs https --trust");

        var mosquitto = Mosquitto.Locate();
        Report(mosquitto is not null, $"Mosquitto: {mosquitto}", "Mosquitto not found (needed for MQTT). Install it from https://mosquitto.org/download/", required: false);

        if (await Network.IsListeningAsync(Mosquitto.UnsecuredServicePort))
        {
            ConsoleUi.Warning("Something listens on port 1883: probably the Mosquitto Windows service, which has no security. If you have admin rights, stop and disable it (as administrator): Stop-Service mosquitto; Set-Service mosquitto -StartupType Disabled");
        }

        return ready;
    }

    public async Task<bool> CheckSetupAsync(SetupContext context)
    {
        ConsoleUi.Heading("Certificates");
        var ready = true;
        foreach (var authority in new[] { CertificateAuthority.Manufacturer, CertificateAuthority.Hospital })
        {
            ready &= Report(context.Files.CaExists(authority), authority.CommonName, $"{authority.CommonName} missing. Run: certificates");
        }
        foreach (var service in new[] { RepositoryLayout.DefaultMqttBroker, RepositoryLayout.DefaultTelemetryWorker, RepositoryLayout.DefaultTelemetryMonitor })
        {
            ready &= Report(File.Exists(context.Files.ServiceCertificate(service)), service, $"{service} certificate missing. Run: certificates");
        }

        ConsoleUi.Heading("Device API user-secrets");
        var keys = await UserSecrets.ListKeysAsync(context.Layout.DeviceApiProject);
        ready &= Report(keys.Contains("ConnectionStrings:DeviceDb"), "ConnectionStrings:DeviceDb is set", "ConnectionStrings:DeviceDb missing. Run: database");
        ready &= Report(keys.Contains("HospitalCa:KeyPassphrase"), "HospitalCa:KeyPassphrase is set", "HospitalCa:KeyPassphrase missing. Run: certificates");

        return ready;
    }

    private static bool Report(bool condition, string okText, string failText, bool required = true)
    {
        if (condition)
        {
            ConsoleUi.Ok(okText);
        }
        else if (required)
        {
            ConsoleUi.Failed(failText);
        }
        else
        {
            ConsoleUi.Warning(failText);
        }

        return condition || !required;
    }
}
