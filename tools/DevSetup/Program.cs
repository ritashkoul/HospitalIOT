using DevSetup.Commands;
using DevSetup.Infrastructure;

var check = new CheckCommand();
var database = new DatabaseCommand();
var certificates = new CertificatesCommand();
ICommand[] commands = [new AllCommand(check, database, certificates), check, database, certificates, new PumpCommand(), new ShowCommand(), new MosquittoCommand(), new ResetCommand()];

try
{
    var commandLine = CommandLine.Parse(args);
    var command = commands.FirstOrDefault(c => c.Name == commandLine.Command);
    if (command is null)
    {
        PrintUsage(commands);
        return commandLine.Command is null ? 0 : 1;
    }

    var context = new SetupContext(RepositoryLayout.Locate(commandLine.Option("out")));
    return await command.RunAsync(commandLine, context);
}
catch (SetupException ex)
{
    ConsoleUi.Failed(ex.Message);
    return 1;
}

static void PrintUsage(IEnumerable<ICommand> commands)
{
    Console.WriteLine("Hospital IoT developer setup");
    Console.WriteLine();
    Console.WriteLine("Usage: dotnet run --project tools/DevSetup -- <command> [options]");
    Console.WriteLine();
    foreach (var command in commands)
    {
        Console.WriteLine($"  {command.Usage,-62} {command.Summary}");
    }
    Console.WriteLine();
    Console.WriteLine("  --out <folder>   write certificates somewhere other than pki/out (for experiments)");
}
