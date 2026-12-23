using DugunSalonTakip.Operator;
using Npgsql;

namespace DugunSalonTakip.Tests;

/// <summary>A database of its own for one test, with the schema in place, and the operator's tool on it.</summary>
internal sealed class AccountFixture : IAsyncDisposable
{
    public const string Email = "ayse.yilmaz@salon.example";
    public const string FullName = "Ayşe Yılmaz";
    public const string TemporaryPassword = "gecici parola 1";

    private readonly string _connectionString;

    private AccountFixture(string connectionString)
    {
        _connectionString = connectionString;
        Database = NpgsqlDataSource.Create(connectionString);
    }

    public ManualClock Clock { get; } = new();

    public NpgsqlDataSource Database { get; }

    public static async Task<AccountFixture> StartAsync(PostgresFixture postgres)
    {
        var accounts = new AccountFixture(await postgres.CreateDatabaseAsync());
        await accounts.OperateAsync("", "migrate");
        return accounts;
    }

    public Task CreateUserAsync(string email = Email, string password = TemporaryPassword, string name = FullName) =>
        OperateAsync(password, "create-user", "--email", email, "--name", name);

    /// <summary>Runs the operator's tool and expects it to succeed.</summary>
    public async Task OperateAsync(string password, params string[] arguments)
    {
        var run = await TryOperateAsync(password, arguments);
        if (run.ExitCode != 0)
        {
            throw new InvalidOperationException($"operator {arguments[0]}: {run.Output}");
        }
    }

    public async Task<OperatorRun> TryOperateAsync(string password, params string[] arguments)
    {
        await using var output = new StringWriter();
        var exitCode = await OperatorHost.RunAsync(arguments, _connectionString, () => password, output, Clock);
        return new OperatorRun(exitCode, output.ToString());
    }

    /// <summary>The rows of a query, each as its values joined with "|".</summary>
    public async Task<string[]> RowsAsync(string sql)
    {
        await using var command = Database.CreateCommand(sql);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<string>();
        while (await reader.ReadAsync())
        {
            var values = new object[reader.FieldCount];
            reader.GetValues(values);
            rows.Add(string.Join('|', values.Select(value =>
                value is DateTime time ? time.ToString("yyyy-MM-dd HH:mm:ss", null) : value.ToString())));
        }

        return [.. rows];
    }

    public ValueTask DisposeAsync() => Database.DisposeAsync();
}

internal sealed record OperatorRun(int ExitCode, string Output);
