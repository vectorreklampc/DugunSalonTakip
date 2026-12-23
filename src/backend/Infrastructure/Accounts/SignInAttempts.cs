using System.Security.Cryptography;
using System.Text;
using DugunSalonTakip.Application.Ports;
using DugunSalonTakip.Domain.Accounts;
using Npgsql;

namespace DugunSalonTakip.Infrastructure.Accounts;

internal sealed class SignInAttempts(NpgsqlDataSource database) : ISignInAttempts
{
    /// <summary>What was typed as the email is stored only as a hash: it may be anything, a password included.</summary>
    public static byte[] KeyOf(string normalizedEmail) => SHA256.HashData(Encoding.UTF8.GetBytes(normalizedEmail));

    public async Task<SignInAttempt> BeginAsync(string email, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var emailHash = KeyOf(email);
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        // The update changes nothing; it locks the row, new or not, so attempts on one email go one by one.
        await using var read = new NpgsqlCommand(
            """
            INSERT INTO sign_in_attempt (email_hash, failed_at) VALUES (@emailHash, '{}')
            ON CONFLICT (email_hash) DO UPDATE SET email_hash = excluded.email_hash
            RETURNING failed_at
            """,
            connection)
        {
            Parameters = { new("emailHash", emailHash) },
        };
        var failures = (DateTime[])(await read.ExecuteScalarAsync(cancellationToken))!;
        var throttle = new SignInThrottle([.. failures.Select(failure => new DateTimeOffset(failure))]);
        if (throttle.HoldsAt(now))
        {
            return new SignInAttempt(Admitted: false, HeldIfWrong: true);
        }

        throttle = throttle.WithFailure(now);
        await using var write = new NpgsqlCommand(
            "UPDATE sign_in_attempt SET failed_at = @failedAt WHERE email_hash = @emailHash", connection)
        {
            Parameters =
            {
                new("failedAt", throttle.Failures.Select(failure => failure.UtcDateTime).ToArray()),
                new("emailHash", emailHash),
            },
        };
        await write.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new SignInAttempt(Admitted: true, HeldIfWrong: throttle.HoldsAt(now));
    }

    public async Task RemoveExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        // The last failure is the newest: once it no longer counts, no hold and no failure of the row does.
        await using var command = database.CreateCommand(
            """
            DELETE FROM sign_in_attempt WHERE email_hash IN (
                SELECT email_hash FROM sign_in_attempt
                WHERE failed_at[cardinality(failed_at)] <= @failedSince
                FOR UPDATE SKIP LOCKED)
            """);
        command.Parameters.AddWithValue("failedSince", now - SignInThrottle.Window);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
