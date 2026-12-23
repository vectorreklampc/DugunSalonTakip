namespace DugunSalonTakip.Domain.Accounts;

/// <summary>A session ends this long after its last request, and this long after sign-in even in constant use.</summary>
public static class SessionLifetime
{
    public static readonly TimeSpan Idle = TimeSpan.FromHours(8);
    public static readonly TimeSpan Longest = TimeSpan.FromDays(7);
}
