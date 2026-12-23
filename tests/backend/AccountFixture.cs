using DugunSalonTakip.Application.Ports;
using DugunSalonTakip.Infrastructure.Accounts;
using DugunSalonTakip.Operator;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DugunSalonTakip.Tests;

/// <summary>
/// A database of its own for one test, with the schema in place, the operator's tool on it and, when started, the API.
/// </summary>
internal sealed class AccountFixture : IAsyncDisposable
{
    public const string Email = "ayse.yilmaz@salon.example";
    public const string FullName = "Ayşe Yılmaz";
    public const string TemporaryPassword = "gecici parola 1";
    public const string OwnPassword = "kendi parolam 1";
    public const string WrongPassword = "yanlis parola 1";

    private readonly string _connectionString;
    private readonly List<Browser> _browsers = [];
    private ApiFixture? _api;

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

    /// <summary>With the API running and one user who has a password of their own.</summary>
    public static async Task<AccountFixture> StartWithUserAsync(
        PostgresFixture postgres, Action<IServiceCollection>? overrides = null)
    {
        var accounts = await StartAsync(postgres);
        await accounts.StartApiAsync(overrides: overrides);
        await accounts.CreateUserWithOwnPasswordAsync();
        return accounts;
    }

    /// <summary>The API on this database and clock; through the gate when one is given.</summary>
    public async Task StartApiAsync(
        Action<WebApplication>? configure = null,
        Action<IServiceCollection>? overrides = null,
        TcpGate? gate = null,
        CapturedLog? log = null)
    {
        var connection = new NpgsqlConnectionStringBuilder(_connectionString);
        connection.Port = gate?.Port ?? connection.Port;
        _api = await ApiFixture.StartAsync(
            connection.ConnectionString,
            configure,
            services =>
            {
                services.AddSingleton<TimeProvider>(Clock);
                overrides?.Invoke(services);
            },
            log);
    }

    public Browser NewBrowser()
    {
        var browser = new Browser(_api!.Client.BaseAddress!);
        _browsers.Add(browser);
        return browser;
    }

    public async Task<Browser> NewSignedInBrowserAsync(string password = OwnPassword, string email = Email)
    {
        var browser = NewBrowser();
        var answer = await browser.SignInAsync(password, email);
        return answer.Status == 200 ? browser : throw new InvalidOperationException($"Sign-in: {answer}");
    }

    /// <summary>Skips the first sign-in, where a user replaces the temporary password.</summary>
    public async Task CreateUserWithOwnPasswordAsync(string email = Email, string password = OwnPassword)
    {
        await CreateUserAsync(email, password);
        await using var update = Database.CreateCommand(
            "UPDATE app_user SET password_is_temporary = false WHERE email = @email");
        update.Parameters.AddWithValue("email", email);
        await update.ExecuteNonQueryAsync();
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

    public async ValueTask DisposeAsync()
    {
        _browsers.ForEach(browser => browser.Dispose());
        if (_api is not null)
        {
            await _api.DisposeAsync();
        }

        await Database.DisposeAsync();
    }
}

internal sealed record OperatorRun(int ExitCode, string Output);

/// <summary>Lets a test do something between the check of a password and what follows from it.</summary>
internal sealed class PausingHasher : IPasswordHasher
{
    private readonly Pbkdf2PasswordHasher _hasher = new();
    private TaskCompletionSource? _checked;
    private ManualResetEventSlim? _goOn;

    public string Decoy => _hasher.Decoy;

    public string Hash(string password) => _hasher.Hash(password);

    public bool Verify(string password, string hash)
    {
        var matches = _hasher.Verify(password, hash);
        _checked?.TrySetResult();
        _goOn?.Wait(TimeSpan.FromSeconds(20));
        return matches;
    }

    /// <summary>Starts the request, waits until it has checked the password, does the rest, then lets it go on.</summary>
    public async Task<T> PauseAsync<T>(Func<Task<T>> request, Func<Task> meanwhile)
    {
        using var goOn = new ManualResetEventSlim();
        _checked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _goOn = goOn;
        var answer = request();
        try
        {
            await _checked.Task.WaitAsync(TimeSpan.FromSeconds(20));
            await meanwhile();
        }
        finally
        {
            _goOn = null;
            goOn.Set();
        }

        return await answer;
    }
}
