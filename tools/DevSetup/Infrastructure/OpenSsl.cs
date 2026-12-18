namespace DevSetup.Infrastructure;

public static class OpenSsl
{
    private const string PassphraseVariable = "DEVSETUP_CA_PASSPHRASE";
    private const string GitForWindowsOpenSsl = @"C:\Program Files\Git\mingw64\bin\openssl.exe";

    public const string PassphraseInput = $"env:{PassphraseVariable}";

    public static string? Locate() =>
        ProcessRunner.FindOnPath("openssl.exe") ?? (File.Exists(GitForWindowsOpenSsl) ? GitForWindowsOpenSsl : null);

    public static async Task RunAsync(IEnumerable<string> arguments, string? passphrase = null)
    {
        var result = await TryRunAsync(arguments, passphrase);
        if (!result.Succeeded)
        {
            throw new SetupException($"OpenSSL failed: {result.Error.Trim()}");
        }
    }

    // The passphrase travels in an environment variable, so it never appears in a process command line.
    public static Task<ProcessResult> TryRunAsync(IEnumerable<string> arguments, string? passphrase = null)
    {
        var executable = Locate() ?? throw new SetupException("OpenSSL was not found. Install Git for Windows or add openssl to PATH.");
        var environment = passphrase is null ? null : new Dictionary<string, string> { [PassphraseVariable] = passphrase };
        return ProcessRunner.RunAsync(executable, arguments, environment);
    }
}
