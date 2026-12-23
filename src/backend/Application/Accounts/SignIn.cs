using System.Buffers.Text;
using System.Security.Cryptography;
using DugunSalonTakip.Application.Ports;
using DugunSalonTakip.Domain.Accounts;
using Microsoft.Extensions.Logging;

namespace DugunSalonTakip.Application.Accounts;

public enum SignInStatus
{
    InvalidCredentials,
    TooManyAttempts,
    Opened,
}

/// <summary>Not a record: its text must not show the token.</summary>
public sealed class SignInResult
{
    internal SignInResult(SignInStatus status) => Status = status;

    public SignInStatus Status { get; }

    /// <summary>Set only when a session was opened.</summary>
    public string Token { get; internal init; } = "";

    public bool PasswordChangeRequired { get; internal init; }
}

/// <summary>Opens a session. The answer does not tell whether the email belongs to a user.</summary>
public sealed partial class SignIn
{
    private const int TokenBytes = 32;

    private readonly IAccountStore _accounts;
    private readonly ISessionStore _sessions;
    private readonly ISignInAttempts _attempts;
    private readonly IPasswordHasher _hasher;
    private readonly TimeProvider _clock;
    private readonly ILogger<SignIn> _logger;

    internal SignIn(
        IAccountStore accounts,
        ISessionStore sessions,
        ISignInAttempts attempts,
        IPasswordHasher hasher,
        TimeProvider clock,
        ILogger<SignIn> logger)
    {
        _accounts = accounts;
        _sessions = sessions;
        _attempts = attempts;
        _hasher = hasher;
        _clock = clock;
        _logger = logger;
    }

    public async Task<SignInResult> ExecuteAsync(string email, string password, CancellationToken cancellationToken)
    {
        var countedAs = EmailAddress.Normalize(email);
        var attempt = await _attempts.BeginAsync(countedAs, _clock.GetUtcNow(), cancellationToken);
        if (!attempt.Admitted)
        {
            return new SignInResult(SignInStatus.TooManyAttempts);
        }

        var credentials = EmailAddress.Parse(email) is { } address
            ? await _accounts.FindAsync(address, cancellationToken)
            : null;
        // Without a user the check runs against the decoy: the time it takes must not tell them apart.
        var matches = _hasher.Verify(password, credentials?.PasswordHash ?? _hasher.Decoy);
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));
        if (credentials is null
            || !matches
            || !await _sessions.OpenAsync(
                new NewSession(token, credentials, countedAs), _clock.GetUtcNow(), cancellationToken))
        {
            return new SignInResult(attempt.HeldIfWrong ? SignInStatus.TooManyAttempts : SignInStatus.InvalidCredentials);
        }

        await RemoveExpiredAsync(cancellationToken);
        return new SignInResult(SignInStatus.Opened)
        {
            Token = token,
            PasswordChangeRequired = credentials.PasswordIsTemporary,
        };
    }

    /// <summary>Old rows tell when a person was at work, so they do not pile up. The user is signed in either way.</summary>
    private async Task RemoveExpiredAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _sessions.RemoveExpiredAsync(_clock.GetUtcNow(), cancellationToken);
            await _attempts.RemoveExpiredAsync(_clock.GetUtcNow(), cancellationToken);
        }
        catch (Exception error)
        {
            LogCleanupFailed(error);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Expired sessions and sign-in attempts were not removed.")]
    private partial void LogCleanupFailed(Exception error);
}
