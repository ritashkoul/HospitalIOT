using System.Diagnostics;
using DevSetup.Infrastructure;
using DevSetup.Pki;

namespace DevSetup.Commands;

// Starts the secure broker from the repository root, because its configuration uses paths relative to it.
public sealed class MosquittoCommand : ICommand
{
    public string Name => "mosquitto";
    public string Usage => "mosquitto";
    public string Summary => "Start the secure MQTT broker on 127.0.0.1:8883 (Ctrl+C stops it). Works from any folder.";

    public async Task<int> RunAsync(CommandLine commandLine, SetupContext context)
    {
        if (!context.Layout.IsDefaultOutput)
        {
            throw new SetupException($"The broker always uses pki/out (see {Mosquitto.ConfigFile}); --out is not supported here.");
        }

        var executable = Mosquitto.Locate()
            ?? throw new SetupException("Mosquitto was not found. Install it from https://mosquitto.org/download/");

        EnsureCertificatesExist(context.Files);

        if (await Network.IsListeningAsync(Mosquitto.SecurePort))
        {
            throw new SetupException($"Port {Mosquitto.SecurePort} is already in use: the broker is probably running in another terminal.");
        }

        ConsoleUi.Heading($"Mosquitto on 127.0.0.1:{Mosquitto.SecurePort}. Press Ctrl+C to stop it.");
        return await RunBrokerAsync(executable, context.Layout.Root);
    }

    private static void EnsureCertificatesExist(PkiFiles files)
    {
        var broker = RepositoryLayout.DefaultMqttBroker;
        string[] required =
        [
            files.CaCertificate(CertificateAuthority.Hospital),
            files.ServiceCertificate(broker),
            Path.Combine(files.ServiceFolder(broker), $"{broker}.key")
        ];

        var missing = required.FirstOrDefault(path => !File.Exists(path));
        if (missing is not null)
        {
            throw new SetupException($"{missing} does not exist. Run: dotnet run --project tools/DevSetup -- certificates");
        }
    }

    private static async Task<int> RunBrokerAsync(string executable, string repositoryRoot)
    {
        var startInfo = new ProcessStartInfo(executable)
        {
            WorkingDirectory = repositoryRoot,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add("-c");
        startInfo.ArgumentList.Add(Mosquitto.ConfigFile);
        startInfo.ArgumentList.Add("-v");

        // Ctrl+C reaches Mosquitto too; this tool only waits for it to shut down cleanly.
        Console.CancelKeyPress += (_, e) => e.Cancel = true;

        using var broker = Process.Start(startInfo) ?? throw new SetupException("Could not start Mosquitto.");
        await broker.WaitForExitAsync();

        ConsoleUi.Heading($"Mosquitto stopped (exit code {broker.ExitCode}).");
        return broker.ExitCode;
    }
}
