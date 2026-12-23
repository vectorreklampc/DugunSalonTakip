using System.Text.Json;
using DugunSalonTakip.Application.Accounts;
using DugunSalonTakip.Domain.Accounts;
using Microsoft.AspNetCore.Http.Features;

namespace DugunSalonTakip.Api;

/// <summary>The body of every refusal that has a reason; the client turns the code into a text.</summary>
internal sealed record ErrorBody(string Error);

internal static class AccountEndpoints
{
    public static void MapAccounts(this IEndpointRouteBuilder routes)
    {
        var accounts = routes.MapGroup("").AddEndpointFilter((context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return next(context);
        });
        accounts.MapPost("/api/sign-in", SignInAsync).AllowAnonymous();
        accounts.MapGet("/api/session", (HttpContext context) => new SessionBody(SessionOf(context).FullName));
        accounts.MapPost("/api/password", SetPasswordAsync).RequireAuthorization(AccessPolicies.TemporaryPassword);
        accounts.MapPost("/api/sign-out", SignOutAsync).RequireAuthorization(AccessPolicies.AnySession);
    }

    private static async Task<IResult> SignInAsync(SignIn signIn, HttpContext context)
    {
        if (await ReadAsync<SignInBody>(context) is not { Email: { } email, Password: { Length: > 0 } password }
            || string.IsNullOrWhiteSpace(email) || !PasswordRule.IsReadable(password))
        {
            return Refuse(StatusCodes.Status400BadRequest, "invalidRequest");
        }

        var result = await signIn.ExecuteAsync(email, password, context.RequestAborted);
        switch (result.Status)
        {
            case SignInStatus.Opened:
                SessionAuthentication.SetCookie(context, result.Token);
                return Results.Ok(new SignedInBody(result.PasswordChangeRequired));
            case SignInStatus.TooManyAttempts:
                return Refuse(StatusCodes.Status429TooManyRequests, "tooManyAttempts");
            default:
                return Refuse(StatusCodes.Status401Unauthorized, "invalidCredentials");
        }
    }

    private static async Task<IResult> SetPasswordAsync(SetPassword setPassword, HttpContext context)
    {
        if (await ReadAsync<NewPasswordBody>(context) is not { NewPassword: { } newPassword }
            || !PasswordRule.IsReadable(newPassword))
        {
            return Refuse(StatusCodes.Status400BadRequest, "invalidRequest");
        }

        return await setPassword.ExecuteAsync(SessionOf(context), newPassword, context.RequestAborted) switch
        {
            SetPasswordResult.Saved => Results.NoContent(),
            SetPasswordResult.Length => Refuse(StatusCodes.Status400BadRequest, "length"),
            SetPasswordResult.Common => Refuse(StatusCodes.Status400BadRequest, "common"),
            SetPasswordResult.SameAsTemporary => Refuse(StatusCodes.Status400BadRequest, "sameAsTemporary"),
            _ => Results.StatusCode(StatusCodes.Status403Forbidden),
        };
    }

    private static async Task<IResult> SignOutAsync(SignOut signOut, HttpContext context)
    {
        await signOut.ExecuteAsync(SessionOf(context), context.RequestAborted);
        SessionAuthentication.RemoveCookie(context);
        return Results.NoContent();
    }

    /// <summary>Set by SessionAuthentication; the access rule has already refused a request without one.</summary>
    private static ActiveSession SessionOf(HttpContext context) => context.Features.GetRequiredFeature<ActiveSession>();

    /// <summary>
    /// Null when the body is missing, broken or too large. Only JSON is read: a form on another site cannot send it.
    /// </summary>
    private static async Task<T?> ReadAsync<T>(HttpContext context) where T : class
    {
        try
        {
            return context.Request.HasJsonContentType()
                ? await context.Request.ReadFromJsonAsync<T>(context.RequestAborted)
                : null;
        }
        // InvalidOperationException: the charset of the body is unknown.
        catch (Exception error) when (error is JsonException or BadHttpRequestException or InvalidOperationException)
        {
            return null;
        }
    }

    private static IResult Refuse(int status, string error) => Results.Json(new ErrorBody(error), statusCode: status);

    // Classes, not records: their text must not show a password.
    private sealed class SignInBody
    {
        public string? Email { get; init; }

        public string? Password { get; init; }
    }

    private sealed class NewPasswordBody
    {
        public string? NewPassword { get; init; }
    }

    private sealed record SignedInBody(bool PasswordChangeRequired);

    private sealed record SessionBody(string FullName);
}
