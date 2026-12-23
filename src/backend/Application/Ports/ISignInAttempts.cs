namespace DugunSalonTakip.Application.Ports;

/// <summary>Admitted: the password may be checked. HeldIfWrong: this was the last attempt before a hold.</summary>
internal readonly record struct SignInAttempt(bool Admitted, bool HeldIfWrong);

/// <summary>Counts the failed sign-ins of each email, registered or not.</summary>
internal interface ISignInAttempts
{
    /// <summary>
    /// Counts the attempt as failed before its password is checked, so that parallel attempts cannot pass the limit; a
    /// session that opens takes it back. During a hold nothing is counted.
    /// </summary>
    Task<SignInAttempt> BeginAsync(string email, DateTimeOffset now, CancellationToken cancellationToken);

    Task RemoveExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken);
}
