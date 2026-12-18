namespace DevSetup.Infrastructure;

public sealed class RepositoryLayout
{
    public const string DefaultMqttBroker = "mqtt-broker";
    public const string DefaultTelemetryWorker = "telemetry-worker";
    public const string DefaultTelemetryMonitor = "telemetry-monitor";

    private RepositoryLayout(string root, string pkiOutput, bool isDefaultOutput)
    {
        Root = root;
        PkiOutput = pkiOutput;
        IsDefaultOutput = isDefaultOutput;
    }

    public string Root { get; }
    public string PkiOutput { get; }
    public bool IsDefaultOutput { get; }

    public string DeviceApiProject => Path.Combine(Root, "src", "DeviceApi");

    public string CaFolder(string caFolderName) => Path.Combine(PkiOutput, caFolderName);
    public string PumpFolder(string serialNumber) => Path.Combine(PkiOutput, "pumps", serialNumber);
    public string ServiceFolder(string name) => Path.Combine(PkiOutput, "services", name);

    public static RepositoryLayout Locate(string? outputOverride)
    {
        var root = FindRoot();
        var defaultOutput = Path.Combine(root, "pki", "out");
        var output = outputOverride is null ? defaultOutput : Path.GetFullPath(outputOverride);
        return new RepositoryLayout(root, output, output == defaultOutput);
    }

    private static string FindRoot()
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            for (var folder = new DirectoryInfo(start); folder is not null; folder = folder.Parent)
            {
                if (File.Exists(Path.Combine(folder.FullName, "HospitalIoT.slnx")))
                {
                    return folder.FullName;
                }
            }
        }

        throw new SetupException("Could not find the HospitalIoT repository (HospitalIoT.slnx). Run the tool from inside the repository.");
    }
}
