using Microsoft.AspNetCore.Authorization;

namespace DugunSalonTakip.Api;

/// <summary>
/// Who may call what. An endpoint without a rule, or with a bare RequireAuthorization(), needs a session with a password
/// of the user's own; the policies below are the exceptions.
/// </summary>
internal static class AccessPolicies
{
    /// <summary>Any session, also one opened with a temporary password.</summary>
    public const string AnySession = "any-session";

    /// <summary>Only a session opened with a temporary password that is still in place.</summary>
    public const string TemporaryPassword = "temporary-password";

    public const string PasswordClaim = "password";
    public const string Temporary = "temporary";
    public const string Own = "own";

    public static void AddAccessPolicies(this IServiceCollection services)
    {
        var ownPassword = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser().RequireClaim(PasswordClaim, Own).Build();

        services.AddAuthorizationBuilder()
            // Applies to every request without a rule of its own, unknown addresses included.
            .SetFallbackPolicy(ownPassword)
            .SetDefaultPolicy(ownPassword)
            .AddPolicy(AnySession, policy => policy.RequireAuthenticatedUser())
            .AddPolicy(TemporaryPassword, policy =>
                policy.RequireAuthenticatedUser().RequireClaim(PasswordClaim, Temporary));
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, DenyResultHandler>();
    }
}
