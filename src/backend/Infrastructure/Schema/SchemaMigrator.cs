using System.Globalization;
using DugunSalonTakip.Application.Ports;
using Npgsql;

namespace DugunSalonTakip.Infrastructure.Schema;

/// <summary>
/// Applies the numbered SQL files of this folder in order, all in one transaction. A file that has been applied
/// somewhere is never edited; a change is a new file.
/// </summary>
internal sealed class SchemaMigrator(NpgsqlDataSource database) : ISchemaMigrator
{
    public async Task<int> MigrateAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        // The number is arbitrary and only has to stay the same: a second migration waits here for the first.
        await ExecuteAsync("SELECT pg_advisory_xact_lock(20270003)");
        await ExecuteAsync(
            "CREATE TABLE IF NOT EXISTS schema_version (version integer PRIMARY KEY, applied_at timestamptz NOT NULL)");

        var applied = await AppliedAsync(connection, cancellationToken);
        var pending = Steps().Where(step => !applied.Contains(step.Version)).ToArray();
        foreach (var (version, sql) in pending)
        {
            await ExecuteAsync(sql);
            await ExecuteAsync(
                "INSERT INTO schema_version (version, applied_at) VALUES (@version, @now)",
                new NpgsqlParameter("version", version), new NpgsqlParameter("now", now));
        }

        await transaction.CommitAsync(cancellationToken);
        return pending.Length;

        async Task ExecuteAsync(string sql, params NpgsqlParameter[] parameters)
        {
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddRange(parameters);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task<HashSet<int>> AppliedAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT version FROM schema_version", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var versions = new HashSet<int>();
        while (await reader.ReadAsync(cancellationToken))
        {
            versions.Add(reader.GetInt32(0));
        }

        return versions;
    }

    private static IEnumerable<(int Version, string Sql)> Steps()
    {
        var assembly = typeof(SchemaMigrator).Assembly;
        return assembly.GetManifestResourceNames()
            .Where(name => name.EndsWith(".sql", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(name =>
            {
                using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
                return (int.Parse(name.AsSpan(0, 4), CultureInfo.InvariantCulture), reader.ReadToEnd());
            });
    }
}
