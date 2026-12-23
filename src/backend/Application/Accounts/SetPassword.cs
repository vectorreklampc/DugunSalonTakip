using DugunSalonTakip.Application.Ports;
using DugunSalonTakip.Domain.Accounts;

namespace DugunSalonTakip.Application.Accounts;

public enum SetPasswordResult
{
    Saved,
    Length,
    Common,
    SameAsTemporary,

    /// <summary>The user has no temporary password, or it was reset meanwhile.</summary>
    NotAllowed,
}

/// <summary>Replaces the temporary password with one the user chose. Only this session goes on.</summary>
public sealed class SetPassword
{
    private readonly IAccountStore _accounts;
    private readonly IPasswordHasher _hasher;

    internal SetPassword(IAccountStore accounts, IPasswordHasher hasher)
    {
        _accounts = accounts;
        _hasher = hasher;
    }

    public async Task<SetPasswordResult> ExecuteAsync(
        ActiveSession session, string newPassword, CancellationToken cancellationToken)
    {
        if (PasswordRule.Check(newPassword) is { } problem)
        {
            return problem == PasswordProblem.Length ? SetPasswordResult.Length : SetPasswordResult.Common;
        }

        if (await _accounts.FindAsync(session.UserId, cancellationToken) is not { PasswordIsTemporary: true } current)
        {
            return SetPasswordResult.NotAllowed;
        }

        if (_hasher.Verify(newPassword, current.PasswordHash))
        {
            return SetPasswordResult.SameAsTemporary;
        }

        return await _accounts.ReplaceTemporaryPasswordAsync(
            current, _hasher.Hash(newPassword), session.Token, cancellationToken)
                ? SetPasswordResult.Saved
                : SetPasswordResult.NotAllowed;
    }
}
