using DevSetup.Infrastructure;
using DevSetup.Pki;

namespace DevSetup.Commands;

public sealed class ShowCommand : ICommand
{
    public string Name => "show";
    public string Usage => "show <certificate file>";
    public string Summary => "Explain what is inside a certificate.";

    public Task<int> RunAsync(CommandLine commandLine, SetupContext context)
    {
        var path = commandLine.RequiredArgument(0, Usage);
        if (!File.Exists(path))
        {
            throw new SetupException($"File not found: {path}");
        }

        var details = CertificateDetails.FromFile(path);
        var now = DateTimeOffset.UtcNow;
        var validity = now < details.ValidFrom ? "NOT YET VALID" : now > details.ValidTo ? "EXPIRED" : "valid now";

        Console.WriteLine();
        Console.WriteLine($"   Subject (who it is for)   {details.Subject}");
        Console.WriteLine($"   Issuer (who signed it)    {details.Issuer}{(details.Subject == details.Issuer ? "  (self-signed root)" : "")}");
        Console.WriteLine($"   Can sign certificates     {(details.IsCertificateAuthority ? "yes, it is a CA" : "no")}");
        Console.WriteLine($"   Allowed use               {string.Join(", ", details.Usages)}");
        if (details.AlternativeNames.Count > 0)
        {
            Console.WriteLine($"   Valid for addresses       {string.Join(", ", details.AlternativeNames)}");
        }
        Console.WriteLine($"   Valid                     {details.ValidFrom:yyyy-MM-dd} to {details.ValidTo:yyyy-MM-dd} ({validity})");
        Console.WriteLine($"   Serial number             {details.SerialNumber}");
        Console.WriteLine($"   SHA-256 thumbprint        {details.Thumbprint}");
        return Task.FromResult(0);
    }
}
