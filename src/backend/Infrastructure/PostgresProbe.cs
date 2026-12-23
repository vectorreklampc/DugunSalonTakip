using DugunSalonTakip.Application.Ports;
using Npgsql;

namespace DugunSalonTakip.Infrastructure;

internal sealed class PostgresProbe : IDatabaseProbe
{
    private readonly string _connectionString;

    public PostgresProbe(string connectionString) =>
        _connectionString = new NpgsqlConnectionStringBuilder(connectionString)
        {
            // A pooled connection that broke would report an error after the database has come back.
            Pooling = false,
            Timeout = 3,
            // Do not wait for the server to confirm a cancelled query.
            CancellationTimeout = -1,
        }.ConnectionString;

    public async Task QueryAsync(CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT 1", connection);
        await command.ExecuteScalarAsync(cancellationToken);
    }
}
