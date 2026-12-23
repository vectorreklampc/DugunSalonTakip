using DugunSalonTakip.Application;
using DugunSalonTakip.Application.Accounts;
using DugunSalonTakip.Infrastructure;

namespace DugunSalonTakip.Api;

/// <summary>The composition root of the API: with OperatorHost, the only place that knows every layer.</summary>
internal static class ApiHost
{
    private const int MaxRequestBytes = 16 * 1024;

    /// <summary>The overrides are for tests: a clock, a log, a paused step.</summary>
    public static WebApplication Create(string[] args, Action<IServiceCollection>? overrides = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.AddServerHeader = false;
            kestrel.Limits.MaxRequestBodySize = MaxRequestBytes;
        });

        var connectionString = builder.Configuration.GetConnectionString("Database");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:Database is not set.");
        }

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(connectionString);
        SessionAuthentication.AddTo(builder.Services);
        builder.Services.AddAccessPolicies();
        overrides?.Invoke(builder.Services);

        var app = builder.Build();
        // Makes the decoy hash now: made during the first sign-in, it would make that one stand out.
        app.Services.GetRequiredService<SignIn>();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapSystemStatus();
        app.MapAccounts();
        return app;
    }
}
