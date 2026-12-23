using System.Security.Cryptography;
using System.Text;
using DugunSalonTakip.Application.Accounts;
using DugunSalonTakip.Application.Ports;
using DugunSalonTakip.Domain.Accounts;
using Npgsql;

namespace DugunSalonTakip.Infrastructure.Accounts;

internal sealed class SessionStore(NpgsqlDataSource database) : ISessionStore
{
    /// <summary>The database keeps only this: whoever reads it cannot take over a session.</summary>
    public static byte[] KeyOf(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));

    public async Task<bool> OpenAsync(NewSession session, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        // FOR SHARE waits for a reset that is under way and then sees its password.
        await using var open = new NpgsqlCommand(
            """
            INSERT INTO user_session (token_hash, user_id, started_at, last_used_at)
            SELECT @tokenHash, id, @now, @now FROM app_user
            WHERE id = @userId AND password_hash = @verifiedHash
            FOR SHARE
            """,
            connection)
        {
            Parameters =
            {
                new("tokenHash", KeyOf(session.Token)),
                new("now", now),
                new("userId", session.Verified.UserId),
                new("verifiedHash", session.Verified.PasswordHash),
            },
        };
        if (await open.ExecuteNonQueryAsync(cancellationToken) == 0)
        {
            return false;
        }

        await using var forget = new NpgsqlCommand("DELETE FROM sign_in_attempt WHERE email_hash = @emailHash", connection)
        {
            Parameters = { new("emailHash", SignInAttempts.KeyOf(session.Email)) },
        };
        await forget.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<ActiveSession?> UseAsync(string token, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand(
            """
            UPDATE user_session AS session SET last_used_at = @now
            FROM app_user
            WHERE session.token_hash = @tokenHash AND app_user.id = session.user_id
                AND session.last_used_at > @idleSince AND session.started_at > @startedSince
            RETURNING app_user.id, app_user.full_name, app_user.password_is_temporary
            """);
        command.Parameters.AddWithValue("tokenHash", KeyOf(token));
        AddTimes(command, now);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken)
            ? new ActiveSession(token, reader.GetGuid(0), reader.GetString(1), reader.GetBoolean(2))
            : null;
    }

    public async Task EndAsync(string token, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("DELETE FROM user_session WHERE token_hash = @tokenHash");
        command.Parameters.AddWithValue("tokenHash", KeyOf(token));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task RemoveExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        // SKIP LOCKED: a row in use by another transaction is left for the next time instead of waited for.
        await using var command = database.CreateCommand(
            """
            DELETE FROM user_session WHERE token_hash IN (
                SELECT token_hash FROM user_session
                WHERE last_used_at <= @idleSince OR started_at <= @startedSince
                FOR UPDATE SKIP LOCKED)
            """);
        AddTimes(command, now);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddTimes(NpgsqlCommand command, DateTimeOffset now)
    {
        command.Parameters.AddWithValue("now", now);
        command.Parameters.AddWithValue("idleSince", now - SessionLifetime.Idle);
        command.Parameters.AddWithValue("startedSince", now - SessionLifetime.Longest);
    }
}
