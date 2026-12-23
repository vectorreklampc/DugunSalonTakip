using DugunSalonTakip.Application.Ports;
using DugunSalonTakip.Domain.Accounts;

namespace DugunSalonTakip.Application.Accounts;

public enum ResetPasswordResult
{
    Reset,
    PasswordLength,
    PasswordCommon,
    UnknownEmail,
}

/// <summary>Replaces a user's password with a temporary one. For the system operator only.</summary>
public sealed class ResetPassword
{
    private readonly IAccountStore _accounts;
    private readonly IPasswordHasher _hasher;
    private readonly TimeProvider _clock;

    internal ResetPassword(IAccountStore accounts, IPasswordHasher hasher, TimeProvider clock)
    {
        _accounts = accounts;
        _hasher = hasher;
        _clock = clock;
    }

    public async Task<ResetPasswordResult> ExecuteAsync(
        string email, string password, CancellationToken cancellationToken = default)
    {
        if (PasswordRule.Check(password) is { } problem)
        {
            return problem == PasswordProblem.Length
                ? ResetPasswordResult.PasswordLength
                : ResetPasswordResult.PasswordCommon;
        }

        return EmailAddress.Parse(email) is { } address
            && await _accounts.ResetPasswordAsync(address, _hasher.Hash(password), _clock.GetUtcNow(), cancellationToken)
                ? ResetPasswordResult.Reset
                : ResetPasswordResult.UnknownEmail;
    }
}
