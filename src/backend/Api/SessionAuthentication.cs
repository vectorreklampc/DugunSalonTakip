using System.Security.Claims;
using DugunSalonTakip.Application.Accounts;
using DugunSalonTakip.Domain.Accounts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace DugunSalonTakip.Api;

/// <summary>Recognises the user by the session cookie. The server decides on every request whether it still counts.</summary>
internal sealed class SessionAuthentication(ResumeSession resumeSession) : IAuthenticationHandler
{
    private const string Scheme = "Session";
    private const string CookieName = "dugunsalontakip-session";

    private HttpContext _context = null!;

    /// <summary>Not AddAuthentication: that also brings Data Protection, which writes keys to disk nobody uses.</summary>
    public static void AddTo(IServiceCollection services) =>
        services.AddAuthenticationCore(options =>
        {
            options.AddScheme<SessionAuthentication>(Scheme, displayName: null);
            options.DefaultScheme = Scheme;
        });

    public static void SetCookie(HttpContext context, string token) =>
        context.Response.Cookies.Append(CookieName, token, CookieFor(context, SessionLifetime.Longest));

    public static void RemoveCookie(HttpContext context) =>
        context.Response.Cookies.Delete(CookieName, CookieFor(context, maxAge: null));

    public Task InitializeAsync(AuthenticationScheme scheme, HttpContext context)
    {
        _context = context;
        return Task.CompletedTask;
    }

    public async Task<AuthenticateResult> AuthenticateAsync()
    {
        // An open endpoint must also answer while the database is down, whoever asks.
        if (_context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null
            || _context.Request.Cookies[CookieName] is not { Length: > 0 } token
            || await resumeSession.ExecuteAsync(token, _context.RequestAborted) is not { } session)
        {
            return AuthenticateResult.NoResult();
        }

        _context.Features.Set(session);
        var password = session.PasswordIsTemporary ? AccessPolicies.Temporary : AccessPolicies.Own;
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(AccessPolicies.PasswordClaim, password)], Scheme));
        return AuthenticateResult.Success(new AuthenticationTicket(user, Scheme));
    }

    // DenyResultHandler answers instead of these two; they only keep the interface honest.
    public Task ChallengeAsync(AuthenticationProperties? properties)
    {
        _context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    public Task ForbidAsync(AuthenticationProperties? properties)
    {
        _context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }

    private static CookieOptions CookieFor(HttpContext context, TimeSpan? maxAge) => new()
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Strict,
        // Local development has no HTTPS; everywhere else a sign-in without it does not work, on purpose.
        Secure = !context.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment(),
        Path = "/",
        MaxAge = maxAge,
    };
}
