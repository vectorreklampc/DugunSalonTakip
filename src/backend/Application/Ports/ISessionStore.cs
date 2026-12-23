using DugunSalonTakip.Application.Accounts;

namespace DugunSalonTakip.Application.Ports;

/// <summary>A sign-in whose password was verified; Email is the one it was counted under.</summary>
internal sealed record NewSession(string Token, Credentials Verified, string Email);

/// <summary>Open sessions. A store keeps no token, only what it needs to recognise one.</summary>
internal interface ISessionStore
{
    /// <summary>
    /// Opens the session and forgets the failed attempts of the email. False when the verified password is no longer the
    /// current one.
    /// </summary>
    Task<bool> OpenAsync(NewSession session, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>The session of the token, counted as used now. Null when there is none or it has ended.</summary>
    Task<ActiveSession?> UseAsync(string token, DateTimeOffset now, CancellationToken cancellationToken);

    Task EndAsync(string token, CancellationToken cancellationToken);

    Task RemoveExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken);
}
