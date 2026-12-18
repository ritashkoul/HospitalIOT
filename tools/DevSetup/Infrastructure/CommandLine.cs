namespace DevSetup.Infrastructure;

public sealed class CommandLine
{
    private readonly Dictionary<string, string> m_Options;

    private CommandLine(string? command, IReadOnlyList<string> arguments, Dictionary<string, string> options)
    {
        Command = command;
        Arguments = arguments;
        m_Options = options;
    }

    public string? Command { get; }
    public IReadOnlyList<string> Arguments { get; }

    public string? Option(string name) => m_Options.GetValueOrDefault(name);

    public string Option(string name, string defaultValue) => m_Options.GetValueOrDefault(name) ?? defaultValue;

    public string RequiredArgument(int index, string usage) =>
        index < Arguments.Count ? Arguments[index] : throw new SetupException($"Missing argument. Usage: {usage}");

    public static CommandLine Parse(string[] args)
    {
        var arguments = new List<string>();
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < args.Length; i++)
        {
            if (args[i].StartsWith("--", StringComparison.Ordinal))
            {
                if (i + 1 >= args.Length)
                {
                    throw new SetupException($"Option {args[i]} needs a value.");
                }
                options[args[i][2..]] = args[++i];
            }
            else
            {
                arguments.Add(args[i]);
            }
        }

        return arguments.Count == 0
            ? new CommandLine(null, [], options)
            : new CommandLine(arguments[0].ToLowerInvariant(), arguments.Skip(1).ToList(), options);
    }
}
