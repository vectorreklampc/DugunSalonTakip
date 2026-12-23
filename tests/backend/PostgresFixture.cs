using System.Diagnostics;
using System.Text.RegularExpressions;
using Npgsql;
using Xunit;

namespace DugunSalonTakip.Tests;

/// <summary>A new, empty PostgreSQL container for one run, on a free loopback port.</summary>
public sealed partial class PostgresFixture : IAsyncLifetime
{
    private static readonly TimeSpan StartLimit = TimeSpan.FromSeconds(60);

    private string? _container;

    public int Port { get; private set; }

    public async ValueTask InitializeAsync()
    {
        try
        {
            // "timeout" ends the container by itself when the run is killed before DisposeAsync.
            _container = await DockerAsync(
                "run", "--detach", "--rm", "--label", "dugunsalontakip.check",
                "--publish", "127.0.0.1::5432", "--tmpfs", "/var/lib/postgresql",
                "--env", "POSTGRES_HOST_AUTH_METHOD=trust",
                "--entrypoint", "timeout", Image(), "900", "docker-entrypoint.sh", "postgres");
            Port = int.Parse((await DockerAsync("port", _container, "5432/tcp")).Split(':')[^1], null);
            await WaitUntilReadyAsync(_container);
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    /// <summary>A new, empty database in the container; the answer is its connection string.</summary>
    public async Task<string> CreateDatabaseAsync()
    {
        var name = $"test_{Guid.NewGuid():N}";
        await using var server = NpgsqlDataSource.Create(ConnectionString("postgres"));
        await using var create = server.CreateCommand($"CREATE DATABASE {name}");
        await create.ExecuteNonQueryAsync();
        return ConnectionString(name);
    }

    public async ValueTask DisposeAsync()
    {
        if (_container is { } container)
        {
            _container = null;
            await DockerAsync("rm", "--force", "--volumes", container);
        }
    }

    private string ConnectionString(string database) =>
        $"Host=127.0.0.1;Port={Port};Database={database};Username=postgres";

    /// <summary>The setup server of the image listens on no TCP port, so an answer over TCP is the final one.</summary>
    private static async Task WaitUntilReadyAsync(string container)
    {
        var watch = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                await DockerAsync("exec", container, "pg_isready", "--host", "127.0.0.1", "--username", "postgres");
                return;
            }
            catch (InvalidOperationException) when (watch.Elapsed < StartLimit)
            {
                await Task.Delay(200);
            }
        }
    }

    /// <summary>Tests and local development use one version: the one in compose.yaml.</summary>
    private static string Image() =>
        ImageLine().Match(File.ReadAllText(Path.Combine(ArchitectureTests.RepositoryRoot, "compose.yaml"))) is
            { Success: true } line
            ? line.Groups[1].Value
            : throw new InvalidOperationException("compose.yaml names no image.");

    private static async Task<string> DockerAsync(params string[] arguments)
    {
        using var docker = Process.Start(new ProcessStartInfo("docker", arguments)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        })!;
        var output = docker.StandardOutput.ReadToEndAsync();
        var error = docker.StandardError.ReadToEndAsync();
        await docker.WaitForExitAsync();

        return docker.ExitCode == 0
            ? (await output).Trim()
            : throw new InvalidOperationException($"docker {arguments[0]} failed: {await error}");
    }

    [GeneratedRegex(@"^\s*image:\s*(\S+)", RegexOptions.Multiline)]
    private static partial Regex ImageLine();
}
