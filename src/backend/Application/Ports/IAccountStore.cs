using DugunSalonTakip.Domain.Accounts;

namespace DugunSalonTakip.Application.Ports;

internal sealed record Credentials(Guid UserId, string PasswordHash, bool PasswordIsTemporary);

/// <summary>Users and their passwords. Each call takes effect as a whole or not at all.</summary>
internal interface IAccountStore
{
    /// <summary>Adds a user with a temporary password and leaves a trace. False when the email is taken.</summary>
    Task<bool> CreateAsync(
        EmailAddress email, string fullName, string passwordHash, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>
    /// Gives the user a temporary password, ends all their sessions, lifts the hold on their email and leaves a trace.
    /// False when no user has the email.
    /// </summary>
    Task<bool> ResetPasswordAsync(
        EmailAddress email, string passwordHash, DateTimeOffset now, CancellationToken cancellationToken);

    Task<Credentials?> FindAsync(EmailAddress email, CancellationToken cancellationToken);

    Task<Credentials?> FindAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Gives the user a password of their own and ends their sessions, except the one of the kept token. False when the
    /// verified temporary password is no longer the current one or the session of the kept token has ended.
    /// </summary>
    Task<bool> ReplaceTemporaryPasswordAsync(
        Credentials verified, string passwordHash, string keptToken, CancellationToken cancellationToken);
}
