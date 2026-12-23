using DugunSalonTakip.Application.Ports;

namespace DugunSalonTakip.Application.Accounts;

/// <summary>Not a record: its text must not show the token or the name.</summary>
public sealed class ActiveSession
{
    internal ActiveSession(string token, Guid userId, string fullName, bool passwordIsTemporary)
    {
        Token = token;
        UserId = userId;
        FullName = fullName;
        PasswordIsTemporary = passwordIsTemporary;
    }

    public Guid UserId { get; }

    public string FullName { get; }

    public bool PasswordIsTemporary { get; }

    internal string Token { get; }
}

/// <summary>Finds the session a request belongs to and extends it.</summary>
public sealed class ResumeSession
{
    private readonly ISessionStore _sessions;
    private readonly TimeProvider _clock;

    internal ResumeSession(ISessionStore sessions, TimeProvider clock)
    {
        _sessions = sessions;
        _clock = clock;
    }

    /// <summary>Null when the token opens nothing, or no longer.</summary>
    public Task<ActiveSession?> ExecuteAsync(string token, CancellationToken cancellationToken) =>
        _sessions.UseAsync(token, _clock.GetUtcNow(), cancellationToken);
}
