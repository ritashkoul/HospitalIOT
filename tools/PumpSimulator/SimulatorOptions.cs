namespace PumpSimulator;

public sealed record SimulatorOptions(string SerialNumber, string DeviceId, string Subject, Uri ApiAddress, string? PumpFolder)
{
    public const string Usage = """
        Usage: PumpSimulator <serialNumber> <deviceId> [--subject /CN=...] [--api https://localhost:7003] [--pump-folder path]

        Example: PumpSimulator SN-PUMP-5001 DEVICE-1019
        """;

    public static SimulatorOptions? Parse(string[] args)
    {
        if (args.Length < 2 || args.Length % 2 != 0)
        {
            return null;
        }

        var named = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 2; i < args.Length; i += 2)
        {
            named[args[i]] = args[i + 1];
        }

        return new SimulatorOptions(
            SerialNumber: args[0],
            DeviceId: args[1],
            Subject: named.GetValueOrDefault("--subject", $"/CN={args[1]}"),
            ApiAddress: new Uri(named.GetValueOrDefault("--api", "https://localhost:7003")),
            PumpFolder: named.GetValueOrDefault("--pump-folder"));
    }
}
