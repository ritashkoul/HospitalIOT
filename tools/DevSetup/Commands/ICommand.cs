using DevSetup.Infrastructure;

namespace DevSetup.Commands;

public interface ICommand
{
    string Name { get; }
    string Usage { get; }
    string Summary { get; }

    Task<int> RunAsync(CommandLine commandLine, SetupContext context);
}
