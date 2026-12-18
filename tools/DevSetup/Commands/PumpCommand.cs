using System.Text.Json;
using System.Text.RegularExpressions;
using DevSetup.Infrastructure;
using DevSetup.Pki;

namespace DevSetup.Commands;

// Simulates the factory: a pump's manufacturer identity, plus the values an admin types into the Admin Web App.
public sealed partial class PumpCommand : ICommand
{
    private static readonly JsonSerializerOptions s_JsonOptions = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public string Name => "pump";
    public string Usage => "pump <serialNumber> [--hospital HOSP-001] [--department ICU-1]";
    public string Summary => "Create a pump's manufacturer certificate (IDevID) and its registration values.";

    public async Task<int> RunAsync(CommandLine commandLine, SetupContext context)
    {
        var serialNumber = commandLine.RequiredArgument(0, Usage);
        if (!SimpleIdentifier().IsMatch(serialNumber))
        {
            throw new SetupException("A serial number may only contain letters, digits and '-'.");
        }

        var folder = context.Files.PumpFolder(serialNumber);
        if (Directory.Exists(folder))
        {
            throw new SetupException($"{folder} already exists.");
        }

        ConsoleUi.Heading($"Pump {serialNumber}");
        var certificateFile = await context.Certificates.IssueAsync(
            CertificateAuthority.Manufacturer, serialNumber, CertificateProfile.PumpIdentity, folder, "idevid");

        var details = CertificateDetails.FromFile(certificateFile);
        var registration = new
        {
            SerialNumber = serialNumber,
            DeviceType = "InfusionPump",
            Manufacturer = "MedTech",
            HospitalId = commandLine.Option("hospital", "HOSP-001"),
            Department = commandLine.Option("department", "ICU-1"),
            ManufacturerIdentity = new
            {
                CertificateThumbprint = details.Thumbprint,
                CertificateSerialNumber = details.SerialNumber,
                details.Issuer,
                details.Subject
            }
        };

        var registrationFile = Path.Combine(folder, "registration.json");
        await File.WriteAllTextAsync(registrationFile, JsonSerializer.Serialize(registration, s_JsonOptions));

        ConsoleUi.Ok($"IDevID created: {certificateFile}");
        ConsoleUi.Ok($"Registration values: {registrationFile}");
        Console.WriteLine();
        Console.WriteLine("   Register it in the Admin Web App (https://localhost:7002) with:");
        Console.WriteLine($"     Serial number             {registration.SerialNumber}");
        Console.WriteLine($"     Manufacturer              {registration.Manufacturer}");
        Console.WriteLine($"     Hospital id / Department  {registration.HospitalId} / {registration.Department}");
        Console.WriteLine($"     Certificate thumbprint    {details.Thumbprint}");
        Console.WriteLine($"     Certificate serial number {details.SerialNumber}");
        Console.WriteLine($"     Certificate issuer        {details.Issuer}");
        Console.WriteLine($"     Certificate subject       {details.Subject}");
        return 0;
    }

    [GeneratedRegex("^[A-Za-z0-9-]+$")]
    private static partial Regex SimpleIdentifier();
}
