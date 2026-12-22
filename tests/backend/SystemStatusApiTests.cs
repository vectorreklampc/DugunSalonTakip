using System.Diagnostics;
using System.Net;
using DugunSalonTakip.Api;
using Xunit;

namespace DugunSalonTakip.Tests;

public class SystemStatusApiTests
{
    private const string Unreachable = """{"status":"databaseUnreachable"}""";

    private static readonly string[] HarmlessHeaders =
        ["Cache-Control", "Content-Length", "Content-Type", "Date", "Transfer-Encoding"];

    private static CancellationToken Cancelled => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reports_database_unreachable_when_connection_is_refused()
    {
        using var database = TcpGate.Closed();
        await using var api = await ApiFixture.StartAsync(database.Port);

        var watch = Stopwatch.StartNew();
        using var response = await api.Client.GetAsync("/api/system-status", Cancelled);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(Unreachable, await response.Content.ReadAsStringAsync(Cancelled));
        Assert.InRange(watch.Elapsed.TotalSeconds, 0, 4.9);
    }

    [Fact]
    public async Task Gives_up_after_three_seconds_when_database_hangs()
    {
        using var database = TcpGate.Silent();
        await using var api = await ApiFixture.StartAsync(database.Port);

        var watch = Stopwatch.StartNew();
        using var response = await api.Client.GetAsync("/api/system-status", Cancelled);

        Assert.Equal(Unreachable, await response.Content.ReadAsStringAsync(Cancelled));
        Assert.InRange(watch.Elapsed.TotalSeconds, 2.9, 4.9);
    }

    [Fact]
    public async Task Status_answer_reveals_nothing_but_the_status()
    {
        using var database = TcpGate.Closed();
        await using var api = await ApiFixture.StartAsync(database.Port);

        using var response = await api.Client.GetAsync("/api/system-status", Cancelled);

        await AssertRevealsOnly(Unreachable, response);
    }

    [Fact]
    public void Api_does_not_start_without_a_connection_string()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            ApiHost.Create(["--environment=Production", "--ConnectionStrings:Database="]));

        Assert.Contains("ConnectionStrings:Database", error.Message, StringComparison.Ordinal);
    }

    internal static async Task AssertRevealsOnly(string body, HttpResponseMessage response)
    {
        Assert.Equal(body, await response.Content.ReadAsStringAsync(Cancelled));
        Assert.Equal("application/json; charset=utf-8", response.Content.Headers.ContentType?.ToString());
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.Empty(response.Headers.Concat(response.Content.Headers).Select(header => header.Key).Except(HarmlessHeaders));
    }
}
