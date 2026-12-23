using DugunSalonTakip.Application.Ports;
using DugunSalonTakip.Domain.Accounts;
using Npgsql;

namespace DugunSalonTakip.Infrastructure.Accounts;

/// <summary>
/// Every transaction on accounts touches the tables in one order, so two of them cannot block each other:
/// app_user, user_session, sign_in_attempt, audit_entry.
/// </summary>
internal sealed class AccountStore(NpgsqlDataSource database) : IAccountStore
{
    public async Task<bool> CreateAsync(
        EmailAddress email, string fullName, string passwordHash, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // One statement is one transaction: no user without a trace.
        await using var command = database.CreateCommand(
            """
            WITH created AS (
                INSERT INTO app_user (id, email, full_name, password_hash, password_is_temporary, created_at)
                VALUES (@id, @email, @fullName, @passwordHash, true, @now)
                ON CONFLICT (email) DO NOTHING
                RETURNING id
            )
            INSERT INTO audit_entry (happened_at, operation, user_id) SELECT @now, 'user-created', id FROM created
            """);
        command.Parameters.AddWithValue("id", Guid.CreateVersion7(now));
        command.Parameters.AddWithValue("email", email.Value);
        command.Parameters.AddWithValue("fullName", fullName);
        command.Parameters.AddWithValue("passwordHash", passwordHash);
        command.Parameters.AddWithValue("now", now);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<bool> ResetPasswordAsync(
        EmailAddress email, string passwordHash, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        // Locks the user first: a sign-in that is about to open a session finishes before, or finds the new password.
        await using var update = new NpgsqlCommand(
            """
            UPDATE app_user SET password_hash = @passwordHash, password_is_temporary = true
            WHERE email = @email RETURNING id
            """,
            connection)
        {
            Parameters = { new("passwordHash", passwordHash), new("email", email.Value) },
        };
        if (await update.ExecuteScalarAsync(cancellationToken) is not Guid userId)
        {
            return false;
        }

        await using var rest = new NpgsqlBatch(connection)
        {
            BatchCommands =
            {
                new("DELETE FROM user_session WHERE user_id = @userId") { Parameters = { new("userId", userId) } },
                new("DELETE FROM sign_in_attempt WHERE email_hash = @emailHash")
                {
                    Parameters = { new("emailHash", SignInAttempts.KeyOf(email.Value)) },
                },
                new("INSERT INTO audit_entry (happened_at, operation, user_id) VALUES (@now, 'password-reset', @userId)")
                {
                    Parameters = { new("now", now), new("userId", userId) },
                },
            },
        };
        await rest.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
