namespace DevSetup.Infrastructure;

public static class Mosquitto
{
    public const int SecurePort = 8883;
    public const int UnsecuredServicePort = 1883;
    public const string ConfigFile = "infra/mosquitto/mosquitto.conf";

    private static readonly string[] s_InstallLocations =
    [
        @"C:\Program Files\mosquitto\mosquitto.exe",
        @"C:\Program Files (x86)\Mosquitto\mosquitto.exe"
    ];

    public static string? Locate() =>
        ProcessRunner.FindOnPath("mosquitto.exe") ?? s_InstallLocations.FirstOrDefault(File.Exists);
}
