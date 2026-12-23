using System.Net;
using Microsoft.AspNetCore.Builder;
using Xunit;

namespace DugunSalonTakip.Tests;

public sealed class AccessTests : IAsyncLifetime
{
    private readonly TcpGate _database = TcpGate.Closed();
    private ApiFixture _api = null!;

    private static CancellationToken Cancelled => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _api = await ApiFixture.StartAsync(_database.Port, app =>
        app.MapMethods("/api/added-without-rule", ["GET", "POST"], () => "secret"));

    public async ValueTask DisposeAsync()
    {
        await _api.DisposeAsync();
        _database.Dispose();
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Endpoint_without_access_rule_is_denied_like_an_unknown_address(string method)
    {
        var added = await AnswerAsync(method, "/api/added-without-rule");

        Assert.Equal(HttpStatusCode.Unauthorized, added.Status);
        Assert.Empty(added.Body);
        Assert.Equal(await AnswerAsync(method, "/api/no-such-address"), added);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("DELETE")]
    [InlineData("OPTIONS")]
    public async Task Wrong_method_on_status_is_denied_like_an_unknown_address(string method)
    {
        var wrongMethod = await AnswerAsync(method, "/api/system-status");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongMethod.Status);
        Assert.Equal(await AnswerAsync(method, "/api/no-such-address"), wrongMethod);
    }

    private async Task<Answer> AnswerAsync(string method, string address)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), address);
        using var response = await _api.Client.SendAsync(request, Cancelled);
        var headers = response.Headers.Concat(response.Content.Headers)
            .Where(header => header.Key != "Date")
            .Select(header => $"{header.Key}: {string.Join(',', header.Value)}")
            .Order();

        return new Answer(
            response.StatusCode, string.Join('\n', headers), await response.Content.ReadAsStringAsync(Cancelled));
    }

    private sealed record Answer(HttpStatusCode Status, string Headers, string Body);
}
