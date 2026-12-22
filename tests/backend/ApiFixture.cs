using DugunSalonTakip.Api;
using Microsoft.AspNetCore.Builder;

namespace DugunSalonTakip.Tests;

/// <summary>The real API on a real Kestrel port, outside Development, against a chosen database port.</summary>
internal sealed class ApiFixture : IAsyncDisposable
{
    private readonly WebApplication _app;

    private ApiFixture(WebApplication app)
    {
        _app = app;
        Client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
    }

    public HttpClient Client { get; }

    public static async Task<ApiFixture> StartAsync(int databasePort, Action<WebApplication>? configure = null)
    {
        var app = ApiHost.Create(
        [
            "--environment=Production",
            "--urls=http://127.0.0.1:0",
            "--Logging:LogLevel:Default=None",
            "--Logging:LogLevel:Microsoft.AspNetCore=None",
            $"--ConnectionStrings:Database=Host=127.0.0.1;Port={databasePort};Database=postgres;Username=postgres",
        ]);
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
