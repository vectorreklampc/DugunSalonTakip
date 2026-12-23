using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace DugunSalonTakip.Api;

/// <summary>
/// Denies without a reason: a bare 401 without a session, the same for an unknown address, and a bare 403 with one. Only
/// a user who must first replace a temporary password is told so.
/// </summary>
internal sealed class DenyResultHandler : IAuthorizationMiddlewareResultHandler
{
    public Task HandleAsync(
        RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Succeeded)
        {
            return next(context);
        }

        if (!authorizeResult.Forbidden)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.Headers.CacheControl = "no-store";
        return context.User.HasClaim(AccessPolicies.PasswordClaim, AccessPolicies.Temporary)
            ? context.Response.WriteAsJsonAsync(new ErrorBody("passwordChangeRequired"), context.RequestAborted)
            : Task.CompletedTask;
    }
}
