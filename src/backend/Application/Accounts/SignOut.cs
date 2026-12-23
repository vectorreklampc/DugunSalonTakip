using DugunSalonTakip.Application.Ports;

namespace DugunSalonTakip.Application.Accounts;

/// <summary>Ends one session; the user's other sessions go on.</summary>
public sealed class SignOut
{
    private readonly ISessionStore _sessions;

    internal SignOut(ISessionStore sessions) => _sessions = sessions;

    public Task ExecuteAsync(ActiveSession session, CancellationToken cancellationToken) =>
        _sessions.EndAsync(session.Token, cancellationToken);
}
