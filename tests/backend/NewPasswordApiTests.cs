using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using DugunSalonTakip.Application.Ports;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static DugunSalonTakip.Tests.AccountFixture;

namespace DugunSalonTakip.Tests;

[Trait("Category", "Postgres")]
public class NewPasswordApiTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private const string ChangeRequired = """{"error":"passwordChangeRequired"}""";

    [Fact]
    public async Task Temporary_password_opens_only_sign_out_and_new_password()
    {
        await using var accounts = await StartAsync(postgres);
        await accounts.StartApiAsync(configure: app =>
        {
            app.MapGet("/api/added-without-rule", () => "secret");
            app.MapGet("/api/added-with-default-rule", () => "secret").RequireAuthorization();
        });
        await accounts.CreateUserAsync();
        var browser = accounts.NewBrowser();

        var signedIn = await browser.SignInAsync(TemporaryPassword);
        Assert.Equal((200, """{"passwordChangeRequired":true}"""), (signedIn.Status, signedIn.Body));

        foreach (var address in new[] { "/api/session", "/api/added-without-rule", "/api/added-with-default-rule" })
        {
            var denied = await browser.SendAsync(HttpMethod.Get, address);
            Assert.Equal((403, ChangeRequired), (denied.Status, denied.Body));
            Assert.Contains("Cache-Control: no-store", denied.Headers, StringComparison.Ordinal);
        }

        Assert.Equal(204, (await browser.SignOutAsync()).Status);
    }

    [Theory]
    [InlineData("onbir harfl", "length")]
    [InlineData("qwerty123456", "common")]
    [InlineData(TemporaryPassword, "sameAsTemporary")]
    public async Task Refuses_short_long_common_and_unchanged_passwords(string password, string error)
    {
        await using var accounts = await StartAsync(postgres);
        await accounts.StartApiAsync();
        await accounts.CreateUserAsync();
        var browser = await accounts.NewSignedInBrowserAsync(TemporaryPassword);

        var refused = await browser.SetPasswordAsync(password);
        Assert.Equal((400, $$"""{"error":"{{error}}"}"""), (refused.Status, refused.Body));
        var tooLong = await browser.SetPasswordAsync(new string('ş', 129));
        Assert.Equal((400, """{"error":"length"}"""), (tooLong.Status, tooLong.Body));
        var missing = await browser.PostAsync("/api/password", JsonContent.Create(new { password }));
        Assert.Equal((400, """{"error":"invalidRequest"}"""), (missing.Status, missing.Body));
        var unreadable = await browser.SetPasswordAsync("kendi parolam \ufffe");
        Assert.Equal((400, """{"error":"invalidRequest"}"""), (unreadable.Status, unreadable.Body));

        Assert.Equal(403, (await browser.SessionAsync()).Status);
    }

    [Theory]
    [InlineData(12)]
    [InlineData(128)]
    public async Task Accepts_twelve_and_128_characters(int length)
    {
        await using var accounts = await StartAsync(postgres);
        await accounts.StartApiAsync();
        await accounts.CreateUserAsync();
        var browser = await accounts.NewSignedInBrowserAsync(TemporaryPassword);
        var password = new string('ş', length);

        Assert.Equal(204, (await browser.SetPasswordAsync(password)).Status);

        Assert.Equal(200, (await accounts.NewBrowser().SignInAsync(password)).Status);
    }

    [Fact]
    public async Task New_password_replaces_the_old_one_and_ends_other_sessions()
    {
        await using var accounts = await StartAsync(postgres);
        await accounts.StartApiAsync();
        await accounts.CreateUserAsync();
        await accounts.CreateUserWithOwnPasswordAsync("mehmet@salon.example");
        var stranger = await accounts.NewSignedInBrowserAsync(email: "mehmet@salon.example");
        var other = await accounts.NewSignedInBrowserAsync(TemporaryPassword);
        var browser = await accounts.NewSignedInBrowserAsync(TemporaryPassword);

        var saved = await browser.SetPasswordAsync(OwnPassword);

        Assert.Equal((204, ""), (saved.Status, saved.Body));
        Assert.Equal(200, (await browser.SessionAsync()).Status);
        Assert.Equal(401, (await other.SessionAsync()).Status);
        Assert.Equal(200, (await stranger.SessionAsync()).Status);
        Assert.Equal(401, (await accounts.NewBrowser().SignInAsync(TemporaryPassword)).Status);
        Assert.Equal(
            """{"passwordChangeRequired":false}""", (await accounts.NewBrowser().SignInAsync(OwnPassword)).Body);
    }

    [Fact]
    public async Task User_with_an_own_password_cannot_set_another()
    {
        await using var accounts = await StartWithUserAsync(postgres);
        var browser = await accounts.NewSignedInBrowserAsync();

        var denied = await browser.SetPasswordAsync("bambaska parola");

        Assert.Equal((403, ""), (denied.Status, denied.Body));
        Assert.Equal(200, (await accounts.NewBrowser().SignInAsync(OwnPassword)).Status);
    }

    [Fact]
    public async Task New_password_that_meets_a_reset_changes_nothing()
    {
        const string resetPassword = "sifirlanan parola";
        var hasher = new PausingHasher();
        await using var accounts = await StartAsync(postgres);
        await accounts.StartApiAsync(overrides: services => services.AddSingleton<IPasswordHasher>(hasher));
        await accounts.CreateUserAsync();
        var browser = await accounts.NewSignedInBrowserAsync(TemporaryPassword);

        var saving = await hasher.PauseAsync(
            () => browser.SetPasswordAsync(OwnPassword),
            () => accounts.OperateAsync(resetPassword, "reset-password", "--email", Email));

        Assert.Equal((403, ""), (saving.Status, saving.Body));
        Assert.Equal(401, (await browser.SessionAsync()).Status);
        Assert.Equal(401, (await accounts.NewBrowser().SignInAsync(OwnPassword)).Status);
        Assert.Equal(
            """{"passwordChangeRequired":true}""", (await accounts.NewBrowser().SignInAsync(resetPassword)).Body);
    }

    [Fact]
    public async Task New_password_whose_body_arrives_after_a_reset_changes_nothing()
    {
        const string resetPassword = "sifirlanan parola";
        const string lastUse = "SELECT last_used_at FROM user_session";
        await using var accounts = await StartAsync(postgres);
        await accounts.StartApiAsync();
        await accounts.CreateUserAsync();
        var browser = await accounts.NewSignedInBrowserAsync(TemporaryPassword);
        var signedInAt = await accounts.RowsAsync(lastUse);
        accounts.Clock.Advance(TimeSpan.FromMinutes(1));
        var rest = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var saving = browser.PostAsync(
            "/api/password", new LateContent($$"""{"newPassword":"{{OwnPassword}}"}""", rest.Task));
        try
        {
            // The use of the session is written when the request is authenticated.
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            while ((await accounts.RowsAsync(lastUse)).SequenceEqual(signedInAt))
            {
                await Task.Delay(20, limit.Token);
            }

            await accounts.OperateAsync(resetPassword, "reset-password", "--email", Email);
        }
        finally
        {
            rest.SetResult();
        }

        var saved = await saving;
        Assert.Equal((403, ""), (saved.Status, saved.Body));
        Assert.Equal(401, (await browser.SessionAsync()).Status);
        Assert.Equal(401, (await accounts.NewBrowser().SignInAsync(OwnPassword)).Status);
        Assert.Equal(
            """{"passwordChangeRequired":true}""", (await accounts.NewBrowser().SignInAsync(resetPassword)).Body);
    }

    /// <summary>JSON that sends its first half at once and the other half when told.</summary>
    private sealed class LateContent : HttpContent
    {
        private readonly byte[] _body;
        private readonly Task _rest;

        public LateContent(string json, Task rest)
        {
            _body = Encoding.UTF8.GetBytes(json);
            _rest = rest;
            Headers.ContentType = new MediaTypeHeaderValue("application/json");
        }

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            var half = _body.Length / 2;
            await stream.WriteAsync(_body.AsMemory(0, half));
            await stream.FlushAsync();
            await _rest;
            await stream.WriteAsync(_body.AsMemory(half));
        }

        protected override bool TryComputeLength(out long length)
        {
            length = _body.Length;
            return true;
        }
    }
}
