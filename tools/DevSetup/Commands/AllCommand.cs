using DevSetup.Infrastructure;

namespace DevSetup.Commands;

public sealed class AllCommand(CheckCommand check, DatabaseCommand database, CertificatesCommand certificates) : ICommand
{
    public string Name => "all";
    public string Usage => "all";
    public string Summary => "Set up a new machine: check, database, certificates.";

    public async Task<int> RunAsync(CommandLine commandLine, SetupContext context)
    {
        if (!await check.CheckPrerequisitesAsync())
        {
            ConsoleUi.Failed("Install the missing prerequisites above, then run again.");
            return 1;
        }

        await database.RunAsync(commandLine, context);
        await certificates.RunAsync(commandLine, context);

        ConsoleUi.Heading("Done. Next: see README.md, section 'Run the system'.");
        return 0;
    }
}
