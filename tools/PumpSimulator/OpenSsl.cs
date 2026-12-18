using System.Diagnostics;

namespace PumpSimulator;

public static class OpenSsl
{
    private const string GitForWindowsOpenSsl = @"C:\Program Files\Git\mingw64\bin\openssl.exe";

    public static async Task RunAsync(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo(Executable())
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"openssl {arguments[0]} failed: {(await error).Trim()} {(await output).Trim()}");
        }
    }

    private static string Executable()
    {
        var onPath = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(folder => Path.Combine(folder, "openssl.exe"))
            .FirstOrDefault(File.Exists);

        return onPath ?? (File.Exists(GitForWindowsOpenSsl)
            ? GitForWindowsOpenSsl
            : throw new InvalidOperationException("openssl.exe was not found on PATH or in Git for Windows."));
    }
}
