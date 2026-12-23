using DugunSalonTakip.Domain.Accounts;
using Xunit;

namespace DugunSalonTakip.Tests;

public class SignInThrottleTests
{
    private static readonly DateTimeOffset Start = new(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Fifth_failure_within_fifteen_minutes_holds_for_fifteen_minutes()
    {
        var throttle = FailuresAt(0, 3, 6, 9);
        Assert.False(throttle.HoldsAt(At(14)));

        throttle = throttle.WithFailure(At(14));

        Assert.True(throttle.HoldsAt(At(14)));
        Assert.True(throttle.HoldsAt(At(29).AddTicks(-1)));
        Assert.False(throttle.HoldsAt(At(29)));
    }

    [Fact]
    public void Failures_older_than_fifteen_minutes_do_not_count()
    {
        var throttle = FailuresAt(0, 3, 6, 9).WithFailure(At(15));

        Assert.False(throttle.HoldsAt(At(15)));
        Assert.Equal([At(3), At(6), At(9), At(15)], throttle.Failures);
    }

    [Fact]
    public void Counting_starts_again_after_a_hold()
    {
        var throttle = FailuresAt(0, 0, 0, 0, 0).WithFailure(At(15));

        Assert.False(throttle.HoldsAt(At(15)));
        Assert.Equal([At(15)], throttle.Failures);
    }

    private static DateTimeOffset At(int minute) => Start.AddMinutes(minute);

    private static SignInThrottle FailuresAt(params int[] minutes) =>
        minutes.Aggregate(new SignInThrottle([]), (throttle, minute) => throttle.WithFailure(At(minute)));
}
