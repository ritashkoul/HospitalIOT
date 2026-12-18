using Npgsql;

namespace DevSetup.Infrastructure;

public sealed class PostgresServer(string host, int port)
{
    public const string Role = "deviceapi";
    public const string Database = "device_db";

    public string Host => host;
    public int Port => port;

    public static PostgresServer FromCommandLine(CommandLine commandLine) =>
        new(commandLine.Option("host", "localhost"), int.Parse(commandLine.Option("port", "5432")));

    public Task<NpgsqlConnection> ConnectAsSuperuserAsync(string password) =>
        OpenAsync(ConnectionString("postgres", "postgres", password), "postgres");

    public Task<NpgsqlConnection> ConnectAsync(string connectionString, string userName) =>
        OpenAsync(connectionString, userName);

    public string ConnectionString(string database, string userName, string password) =>
        new NpgsqlConnectionStringBuilder
        {
            Host = host, Port = port, Database = database, Username = userName, Password = password
        }.ConnectionString;

    public static async Task ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public static async Task<bool> ExistsAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand($"SELECT EXISTS ({sql})", connection);
        return (bool)(await command.ExecuteScalarAsync())!;
    }

    private static async Task<NpgsqlConnection> OpenAsync(string connectionString, string userName)
    {
        var connection = new NpgsqlConnection(connectionString);
        try
        {
            await connection.OpenAsync();
            return connection;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.InvalidPassword)
        {
            await connection.DisposeAsync();
            throw new SetupException($"Wrong password for {userName}.");
        }
        catch (NpgsqlException ex)
        {
            await connection.DisposeAsync();
            throw new SetupException($"Cannot reach PostgreSQL: {ex.Message}");
        }
    }
}
