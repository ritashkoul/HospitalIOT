using System.Text.Json;

namespace DevSetup.Infrastructure;

public static class UserSecrets
{
    // Values go through standard input as JSON, so they never appear in a command line or shell history.
    public static async Task SetAsync(string projectFolder, IReadOnlyDictionary<string, string> secrets)
    {
        var result = await ProcessRunner.RunAsync(
            "dotnet",
            ["user-secrets", "set", "--project", projectFolder],
            standardInput: JsonSerializer.Serialize(secrets));

        if (!result.Succeeded)
        {
            throw new SetupException($"Saving user-secrets failed: {result.Error.Trim()} {result.Output.Trim()}");
        }
    }

    public static async Task RemoveAsync(string projectFolder, string key)
    {
        var result = await ProcessRunner.RunAsync("dotnet", ["user-secrets", "remove", key, "--project", projectFolder]);
        if (!result.Succeeded)
        {
            throw new SetupException($"Removing user-secret {key} failed: {result.Error.Trim()} {result.Output.Trim()}");
        }
    }

    public static async Task<IReadOnlySet<string>> ListKeysAsync(string projectFolder)
    {
        var result = await ProcessRunner.RunAsync("dotnet", ["user-secrets", "list", "--project", projectFolder]);
        if (!result.Succeeded)
        {
            return new HashSet<string>();
        }

        return result.Output
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(line => line.Contains(" = "))
            .Select(line => line[..line.IndexOf(" = ", StringComparison.Ordinal)])
            .ToHashSet();
    }
}
