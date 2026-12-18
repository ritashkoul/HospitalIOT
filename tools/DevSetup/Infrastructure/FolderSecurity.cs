namespace DevSetup.Infrastructure;

public static class FolderSecurity
{
    public static async Task CreatePrivateFolderAsync(string folder)
    {
        Directory.CreateDirectory(folder);

        if (OperatingSystem.IsWindows())
        {
            await ProcessRunner.RunAsync("icacls", [folder, "/inheritance:r", "/grant:r", $"{Environment.UserName}:(OI)(CI)F"]);
        }
    }
}
