using DugunSalonTakip.Domain.Accounts;

namespace DugunSalonTakip.Application.Ports;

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
}
