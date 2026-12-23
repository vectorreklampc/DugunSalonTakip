using DugunSalonTakip.Application.Ports;
using DugunSalonTakip.Domain.Accounts;

namespace DugunSalonTakip.Application.Accounts;

public enum CreateUserResult
{
    Created,
    InvalidEmail,
    InvalidName,
    PasswordLength,
    PasswordCommon,
    EmailTaken,
}

/// <summary>Opens an account with a temporary password. For the system operator only.</summary>
public sealed class CreateUser
{
    private const int MaxNameLength = 100;

    private readonly IAccountStore _accounts;
    private readonly IPasswordHasher _hasher;
    private readonly TimeProvider _clock;

    internal CreateUser(IAccountStore accounts, IPasswordHasher hasher, TimeProvider clock)
    {
        _accounts = accounts;
        _hasher = hasher;
        _clock = clock;
    }

    public async Task<CreateUserResult> ExecuteAsync(
        string email, string fullName, string password, CancellationToken cancellationToken = default)
    {
        if (EmailAddress.Parse(email) is not { } address)
        {
            return CreateUserResult.InvalidEmail;
        }

        var name = fullName.Trim();
        if (name.Length is 0 or > MaxNameLength || name.Any(char.IsControl))
        {
            return CreateUserResult.InvalidName;
        }

        if (PasswordRule.Check(password) is { } problem)
        {
            return problem == PasswordProblem.Length ? CreateUserResult.PasswordLength : CreateUserResult.PasswordCommon;
        }

        return await _accounts.CreateAsync(address, name, _hasher.Hash(password), _clock.GetUtcNow(), cancellationToken)
            ? CreateUserResult.Created
            : CreateUserResult.EmailTaken;
    }
}
