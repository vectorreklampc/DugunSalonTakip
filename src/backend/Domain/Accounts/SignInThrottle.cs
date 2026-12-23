namespace DugunSalonTakip.Domain.Accounts;

/// <summary>
/// The failed sign-ins of one email that still count, oldest first. The fifth within the window starts a hold; attempts
/// during a hold are not recorded, so they do not extend it.
/// </summary>
public sealed record SignInThrottle(IReadOnlyList<DateTimeOffset> Failures)
{
    /// <summary>How long a failure counts, and how long a hold lasts.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private const int Limit = 5;

    public bool HoldsAt(DateTimeOffset now) => Failures.Count >= Limit && now < Failures[^1] + Window;

    public SignInThrottle WithFailure(DateTimeOffset now) =>
        new([.. Failures.Where(failure => now < failure + Window), now]);
}
