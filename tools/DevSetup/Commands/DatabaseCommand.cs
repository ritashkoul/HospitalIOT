using System.Security.Cryptography;
using DevSetup.Infrastructure;
using Npgsql;
using static DevSetup.Infrastructure.PostgresServer;

namespace DevSetup.Commands;

// Creates the Device API's own database, owned by a least-privilege role. Safe to run again:
// it creates what is missing and gives the role a fresh generated password, saved only in user-secrets.
public sealed class DatabaseCommand : ICommand
{
    public const string ConnectionStringSecret = "ConnectionStrings:DeviceDb";

    public string Name => "database";
    public string Usage => "database [--host localhost] [--port 5432]";
    public string Summary => "Create the deviceapi role and device_db, save the connection string, apply migrations.";

    public async Task<int> RunAsync(CommandLine commandLine, SetupContext context)
    {
        var server = FromCommandLine(commandLine);

        ConsoleUi.Heading($"Database {Database} on {server.Host}:{server.Port}");
        var superuserPassword = ConsoleUi.ReadSecret("Password for the postgres superuser");
        var rolePassword = NewPassword();

        await using (var connection = await server.ConnectAsSuperuserAsync(superuserPassword))
        {
            await CreateRoleAndDatabaseAsync(connection, rolePassword);
        }
        ConsoleUi.Ok($"Role {Role} and database {Database} are ready");

        var connectionString = server.ConnectionString(Database, Role, rolePassword);
        await using (await server.ConnectAsync(connectionString, Role))
        {
            ConsoleUi.Ok($"{Role} can log in to {Database}");
        }

        await UserSecrets.SetAsync(context.Layout.DeviceApiProject, new Dictionary<string, string> { [ConnectionStringSecret] = connectionString });
        ConsoleUi.Ok($"{ConnectionStringSecret} saved to the Device API's user-secrets");

        await ApplyMigrationsAsync(context);
        ConsoleUi.Ok("Migrations applied");
        return 0;
    }

    private static async Task CreateRoleAndDatabaseAsync(NpgsqlConnection connection, string rolePassword)
    {
        if (!await ExistsAsync(connection, $"SELECT FROM pg_roles WHERE rolname = '{Role}'"))
        {
            await ExecuteAsync(connection, $"CREATE ROLE {Role} LOGIN");
        }
        // Generated from letters and digits only, so it is safe inside the SQL literal.
        await ExecuteAsync(connection, $"ALTER ROLE {Role} WITH LOGIN PASSWORD '{rolePassword}'");

        if (!await ExistsAsync(connection, $"SELECT FROM pg_database WHERE datname = '{Database}'"))
        {
            await ExecuteAsync(connection, $"CREATE DATABASE {Database} OWNER {Role}");
        }

        await ExecuteAsync(connection, $"REVOKE ALL ON DATABASE {Database} FROM PUBLIC");
    }

    private static async Task ApplyMigrationsAsync(SetupContext context)
    {
        ConsoleUi.Step("Applying migrations (builds the Device API, so it must not be running)...");
        var result = await ProcessRunner.RunAsync("dotnet", ["ef", "database", "update", "--project", context.Layout.DeviceApiProject]);
        if (!result.Succeeded)
        {
            var lastLines = string.Join(Environment.NewLine, result.Output.Split('\n').TakeLast(8));
            throw new SetupException($"Applying migrations failed. Is dotnet-ef installed and the Device API stopped?{Environment.NewLine}{lastLines}");
        }
    }

    private static string NewPassword()
    {
        const string characters = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";
        return RandomNumberGenerator.GetString(characters, 32);
    }
}
