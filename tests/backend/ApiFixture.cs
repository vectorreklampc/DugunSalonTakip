using DugunSalonTakip.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DugunSalonTakip.Tests;

/// <summary>The real API on a real Kestrel port, outside Development, against a chosen database.</summary>
internal sealed class ApiFixture : IAsyncDisposable
{
    private readonly WebApplication _app;

    private ApiFixture(WebApplication app)
    {
        _app = app;
        Client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
    }

    public HttpClient Client { get; }

    /// <summary>Every operation the API offers, as "METHOD /address".</summary>
    public string[] Operations =>
        [.. _app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["ANY"])
                .Select(method => $"{method} {endpoint.RoutePattern.RawText}"))
            .Order(StringComparer.Ordinal)];

    public static Task<ApiFixture> StartAsync(int databasePort, Action<WebApplication>? configure = null) =>
        StartAsync($"Host=127.0.0.1;Port={databasePort};Database=postgres;Username=postgres", configure);

    /// <summary>With a log, everything down to Trace goes into it; without one, nothing is logged.</summary>
    public static async Task<ApiFixture> StartAsync(
        string connectionString,
        Action<WebApplication>? configure = null,
        Action<IServiceCollection>? overrides = null,
        CapturedLog? log = null)
    {
        var level = log is null ? LogLevel.None : LogLevel.Trace;
        var app = ApiHost.Create(
            [
                "--environment=Production",
                "--urls=http://127.0.0.1:0",
                $"--Logging:LogLevel:Default={level}",
                $"--Logging:LogLevel:Microsoft.AspNetCore={level}",
                $"--ConnectionStrings:Database={connectionString}",
            ],
            services =>
            {
                if (log is not null)
                {
                    services.AddLogging(logging => logging.ClearProviders().AddProvider(log));
                }

                overrides?.Invoke(services);
            });
        configure?.Invoke(app);
        await app.StartAsync();
        return new ApiFixture(app);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.DisposeAsync();
    }
}
