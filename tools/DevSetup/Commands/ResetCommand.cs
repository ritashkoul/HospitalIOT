using DevSetup.Infrastructure;
using static DevSetup.Infrastructure.PostgresServer;

namespace DevSetup.Commands;

// Undoes what database and certificates created, so a machine can be set up again from nothing.
public sealed class ResetCommand : ICommand
{
    private const string DatabaseTarget = "database";
    private const string CertificatesTarget = "certificates";

    public string Name => "reset";
    public string Usage => "reset [database | certificates]";
    public string Summary => "DELETE the database, the certificates and their secrets (both if no target is given).";

    public async Task<int> RunAsync(CommandLine commandLine, SetupContext context)
    {
        var target = commandLine.Arguments.Count > 0 ? commandLine.Arguments[0].ToLowerInvariant() : null;
        if (target is not (null or DatabaseTarget or CertificatesTarget))
        {
            throw new SetupException($"Unknown target '{target}'. Usage: {Usage}");
        }

        var resetDatabase = target is null or DatabaseTarget;
        var resetCertificates = target is null or CertificatesTarget;

        ConsoleUi.Heading("Reset: this permanently deletes");
        if (resetDatabase)
        {
            ConsoleUi.Step($"- database {Database} (every registered device) and role {Role}");
            ConsoleUi.Step($"- the Device API secret {DatabaseCommand.ConnectionStringSecret}");
        }
        if (resetCertificates)
        {
            ConsoleUi.Step($"- {context.Layout.PkiOutput} (both CAs, every pump and service certificate and key)");
            if (context.Layout.IsDefaultOutput)
            {
                ConsoleUi.Step($"- the Device API secret {CertificatesCommand.HospitalCaPassphraseSecret}");
            }
        }

        if (!ConsoleUi.Confirm("Stop the Device API and Mosquitto first.", "reset"))
        {
            ConsoleUi.Skipped("Nothing was deleted.");
            return 1;
        }

        if (resetDatabase)
        {
            await ResetDatabaseAsync(commandLine, context);
        }
        if (resetCertificates)
        {
            await ResetCertificatesAsync(context);
        }

        ConsoleUi.Heading("Done. Set up again with: dotnet run --project tools/DevSetup -- all");
        return 0;
    }

    private static async Task ResetDatabaseAsync(CommandLine commandLine, SetupContext context)
    {
        ConsoleUi.Heading("Database");
        var server = FromCommandLine(commandLine);
        var superuserPassword = ConsoleUi.ReadSecret("Password for the postgres superuser");

        await using (var connection = await server.ConnectAsSuperuserAsync(superuserPassword))
        {
            // The role owns the database, so the database must go first.
            await ExecuteAsync(connection, $"DROP DATABASE IF EXISTS {Database} WITH (FORCE)");
            ConsoleUi.Ok($"Database {Database} dropped");
            await ExecuteAsync(connection, $"DROP ROLE IF EXISTS {Role}");
            ConsoleUi.Ok($"Role {Role} dropped");
        }

        await RemoveSecretAsync(context, DatabaseCommand.ConnectionStringSecret);
    }

    private static async Task ResetCertificatesAsync(SetupContext context)
    {
        ConsoleUi.Heading("Certificates");
        var folder = context.Layout.PkiOutput;
        if (Directory.Exists(folder))
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (IOException)
            {
                throw new SetupException($"Could not delete {folder}: a file is in use. Stop Mosquitto, the Device API and the Telemetry Worker, then run again.");
            }
            ConsoleUi.Ok($"{folder} deleted");
        }
        else
        {
            ConsoleUi.Skipped($"{folder} does not exist");
        }

        if (context.Layout.IsDefaultOutput)
        {
            await RemoveSecretAsync(context, CertificatesCommand.HospitalCaPassphraseSecret);
        }
    }

    private static async Task RemoveSecretAsync(SetupContext context, string key)
    {
        var keys = await UserSecrets.ListKeysAsync(context.Layout.DeviceApiProject);
        if (!keys.Contains(key))
        {
            ConsoleUi.Skipped($"{key} was not set");
            return;
        }

        await UserSecrets.RemoveAsync(context.Layout.DeviceApiProject, key);
        ConsoleUi.Ok($"{key} removed from the Device API's user-secrets");
    }
}
