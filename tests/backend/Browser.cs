using System.Net.Http.Json;
using Xunit;

namespace DugunSalonTakip.Tests;

/// <summary>
/// One browser of one user. It carries the session cookie by hand: the cookie is Secure and the test server has no
/// HTTPS, so a real cookie store would not send it.
/// </summary>
internal sealed class Browser(Uri server) : IDisposable
{
    private readonly HttpClient _client = new(new SocketsHttpHandler { UseCookies = false }) { BaseAddress = server };

    /// <summary>"name=value", or null without a cookie.</summary>
    public string? Cookie { get; set; }

    public Task<Answer> SignInAsync(string password, string email = AccountFixture.Email) =>
        PostAsync("/api/sign-in", JsonContent.Create(new { email, password }));

    public Task<Answer> SessionAsync() => SendAsync(HttpMethod.Get, "/api/session");

    public Task<Answer> SetPasswordAsync(string newPassword) =>
        PostAsync("/api/password", JsonContent.Create(new { newPassword }));

    public Task<Answer> SignOutAsync() => PostAsync("/api/sign-out");

    public Task<Answer> PostAsync(string address, HttpContent? content = null) =>
        SendAsync(HttpMethod.Post, address, content);

    public async Task<Answer> SendAsync(HttpMethod method, string address, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, address) { Content = content };
        if (Cookie is not null)
        {
            request.Headers.Add("Cookie", Cookie);
        }

        using var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);
        var setCookie = response.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies.Single() : null;
        if (setCookie is not null)
        {
            var pair = setCookie.Split(';')[0];
            Cookie = pair.EndsWith('=') ? null : pair;
        }

        var headers = response.Headers.Concat(response.Content.Headers)
            .Where(header => header.Key is not ("Date" or "Set-Cookie"))
            .Select(header => $"{header.Key}: {string.Join(',', header.Value)}")
            .Order(StringComparer.Ordinal);
        return new Answer(
            (int)response.StatusCode,
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken),
            string.Join('\n', headers),
            setCookie);
    }

    public void Dispose() => _client.Dispose();
}

internal sealed record Answer(int Status, string Body, string Headers, string? SetCookie);
