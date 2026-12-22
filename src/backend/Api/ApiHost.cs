using DugunSalonTakip.Application;
using DugunSalonTakip.Infrastructure;
using Microsoft.AspNetCore.Authorization;

namespace DugunSalonTakip.Api;

/// <summary>The composition root: the only place that knows every layer.</summary>
internal static class ApiHost
{
    public static WebApplication Create(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.AddServerHeader = false);

        var connectionString = builder.Configuration.GetConnectionString("Database");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:Database is not set.");
        }

        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(connectionString);
        builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, DenyResultHandler>();
        // Applies to every request without a rule of its own, unknown addresses included.
        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        var app = builder.Build();
        app.UseAuthorization();
        app.MapSystemStatus();
        return app;
    }
}
