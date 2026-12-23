using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DugunSalonTakip.Application.Ports;
using DugunSalonTakip.Infrastructure.Accounts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static DugunSalonTakip.Tests.AccountFixture;

namespace DugunSalonTakip.Tests;

[Trait("Category", "Postgres")]
public class SignInApiTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private const string Invalid = """{"error":"invalidCredentials"}""";
    private const string TooMany = """{"error":"tooManyAttempts"}""";
    private const string Unregistered = "kimse@salon.example";

    [Fact]
    public async Task User_signs_in_and_reads_their_name()
    {
        await using var accounts = await StartWithUserAsync(postgres);
        var browser = accounts.NewBrowser();

        var signedIn = await browser.SignInAsync(OwnPassword);

        Assert.Equal((200, """{"passwordChangeRequired":false}"""), (signedIn.Status, signedIn.Body));
        Assert.Contains("Cache-Control: no-store", signedIn.Headers, StringComparison.Ordinal);
        Assert.Equal(
            ["httponly", "max-age=604800", "path=/", "samesite=strict", "secure"],
            signedIn.SetCookie!.Split("; ")[1..].Order());

        var session = await browser.SessionAsync();
        Assert.Equal(200, session.Status);
        Assert.Contains("Cache-Control: no-store", session.Headers, StringComparison.Ordinal);
        using var body = JsonDocument.Parse(session.Body);
        var property = Assert.Single(body.RootElement.EnumerateObject());
        Assert.Equal(("fullName", FullName), (property.Name, property.Value.GetString()));
    }

    [Theory]
    [InlineData("AYSE.YILMAZ@SALON.EXAMPLE")]
    [InlineData("  ayse.yilmaz@salon.example ")]
    public async Task Email_case_and_outer_spaces_make_no_difference(string email)
    {
        await using var accounts = await StartWithUserAsync(postgres);

        Assert.Equal(200, (await accounts.NewBrowser().SignInAsync(OwnPassword, email)).Status);
    }

    [Fact]
    public async Task Unknown_email_and_wrong_password_get_the_same_answer()
    {
        await using var accounts = await StartWithUserAsync(postgres);
        var browser = accounts.NewBrowser();

        var wrongPassword = await browser.SignInAsync(WrongPassword);

        Assert.Equal((401, Invalid, null), (wrongPassword.Status, wrongPassword.Body, wrongPassword.SetCookie));
        Assert.Equal(wrongPassword, await browser.SignInAsync(OwnPassword, Unregistered));
        Assert.Equal(wrongPassword, await browser.SignInAsync(OwnPassword, "e-posta değil"));
        Assert.Equal(wrongPassword, await browser.SignInAsync(OwnPassword, "nul\0@salon.example"));
    }

    [Fact]
    public async Task Hold_refuses_the_right_password_until_it_ends_and_is_not_extended()
    {
        await using var accounts = await StartWithUserAsync(postgres);
        var browser = accounts.NewBrowser();
        await FailAsync(browser, 4);

        // The fifth failure starts the hold, and its answer says so.
        var fifth = await browser.SignInAsync(WrongPassword);
        Assert.Equal((429, TooMany), (fifth.Status, fifth.Body));
        Assert.Equal(fifth, await browser.SignInAsync(OwnPassword));

        accounts.Clock.Advance(TimeSpan.FromMinutes(14));
        Assert.Equal(fifth, await browser.SignInAsync(WrongPassword));

        accounts.Clock.Advance(TimeSpan.FromSeconds(59));
        Assert.Equal(fifth, await browser.SignInAsync(OwnPassword));

        accounts.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(200, (await browser.SignInAsync(OwnPassword)).Status);
    }

    [Fact]
    public async Task Failures_spread_over_more_than_fifteen_minutes_do_not_hold()
    {
        await using var accounts = await StartWithUserAsync(postgres);
        var browser = accounts.NewBrowser();

        for (var failure = 0; failure < 8; failure++)
        {
            Assert.Equal(401, (await browser.SignInAsync(WrongPassword)).Status);
            accounts.Clock.Advance(TimeSpan.FromMinutes(4));
        }

        Assert.Equal(200, (await browser.SignInAsync(OwnPassword)).Status);
    }

    [Fact]
    public async Task Right_password_after_four_failures_resets_the_count()
    {
        await using var accounts = await StartWithUserAsync(postgres);
        var browser = accounts.NewBrowser();

        await FailAsync(browser, 4);
        Assert.Equal(200, (await browser.SignInAsync(OwnPassword)).Status);
        await FailAsync(browser, 4);
        Assert.Equal(200, (await browser.SignInAsync(OwnPassword)).Status);
    }

    [Fact]
    public async Task Unregistered_email_is_held_the_same_way()
    {
        await using var accounts = await StartWithUserAsync(postgres);
        var browser = accounts.NewBrowser();

        for (var attempt = 1; attempt <= 6; attempt++)
        {
            var registered = await browser.SignInAsync(WrongPassword);
            Assert.Equal(attempt < 5 ? 401 : 429, registered.Status);
            Assert.Equal(registered, await browser.SignInAsync(WrongPassword, Unregistered));
        }

        // Another spelling of the email is the same email.
        Assert.Equal(429, (await browser.SignInAsync(WrongPassword, $" {Unregistered.ToUpperInvariant()}")).Status);
        accounts.Clock.Advance(TimeSpan.FromMinutes(15));
        Assert.Equal(401, (await browser.SignInAsync(WrongPassword, Unregistered)).Status);
    }

    [Fact]
    public async Task Parallel_attempts_do_not_pass_the_limit()
    {
        var hasher = new CountingHasher();
        await using var accounts = await StartWithUserAsync(
            postgres, services => services.AddSingleton<IPasswordHasher>(hasher));
        var browser = accounts.NewBrowser();

        var answers = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => browser.SignInAsync(WrongPassword)));

        Assert.Equal(5, hasher.Checks);
        Assert.Equal(4, answers.Count(answer => answer.Status == 401));
        Assert.Equal(16, answers.Count(answer => answer.Status == 429));
    }

    [Fact]
    public async Task Hold_leaves_an_open_session_working()
    {
        await using var accounts = await StartWithUserAsync(postgres);
        var open = await accounts.NewSignedInBrowserAsync();
        var other = accounts.NewBrowser();

        await FailAsync(other, 4);
        Assert.Equal(429, (await other.SignInAsync(WrongPassword)).Status);

        Assert.Equal(200, (await open.SessionAsync()).Status);
    }

    [Fact]
    public async Task Another_users_sign_in_removes_only_expired_rows()
    {
        await using var accounts = await StartWithUserAsync(postgres);
        await accounts.CreateUserWithOwnPasswordAsync("mehmet@salon.example");
        var idle = await accounts.NewSignedInBrowserAsync();
        await FailAsync(accounts.NewBrowser(), 1, "eski@salon.example");

        accounts.Clock.Advance(TimeSpan.FromHours(7));
        var open = await accounts.NewSignedInBrowserAsync();
        accounts.Clock.Advance(TimeSpan.FromHours(1));
        await FailAsync(accounts.NewBrowser(), 4, Unregistered);
        Assert.Equal(429, (await accounts.NewBrowser().SignInAsync(WrongPassword, Unregistered)).Status);
        await FailAsync(accounts.NewBrowser(), 1, "yeni@salon.example");

        await accounts.NewSignedInBrowserAsync(email: "mehmet@salon.example");

        Assert.Equal(["2"], await accounts.RowsAsync("SELECT count(*) FROM user_session"));
        Assert.Equal(["1", "5"], await accounts.RowsAsync("SELECT cardinality(failed_at) FROM sign_in_attempt ORDER BY 1"));
        Assert.Equal(200, (await open.SessionAsync()).Status);
        Assert.Equal(401, (await idle.SessionAsync()).Status);
        Assert.Equal(429, (await accounts.NewBrowser().SignInAsync(WrongPassword, Unregistered)).Status);
    }

    [Theory]
    [InlineData("application/json", "")]
    [InlineData("application/json", "null")]
    [InlineData("application/json", """{"email":"ayse.yilmaz@salon.example"}""")]
    [InlineData("application/json", """{"email":"ayse.yilmaz@salon.example","password":""}""")]
    [InlineData("application/json", """{"email":" ","password":"yanlis parola 1"}""")]
    [InlineData("application/json", """{"email":"ayse.yilmaz@salon.example","password":"\ud800"}""")]
    [InlineData("application/json", """{"email":"ayse.yilmaz@salon.example","password":"yanlis parola \ufffe"}""")]
    [InlineData("application/json", """{"email":"ayse.yilmaz@salon.example","password":7}""")]
    [InlineData("application/json", """{"email":"ayse""")]
    [InlineData("application/json; charset=yok", """{"email":"ayse.yilmaz@salon.example","password":"yanlis parola 1"}""")]
    [InlineData("text/plain", """{"email":"ayse.yilmaz@salon.example","password":"yanlis parola 1"}""")]
    public async Task Broken_request_is_refused_and_not_counted(string type, string body)
    {
        await using var accounts = await StartWithUserAsync(postgres);
        var content = new StringContent(body, Encoding.UTF8);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse(type);
        content.Headers.ContentType.CharSet ??= "utf-8";

        var answer = await accounts.NewBrowser().PostAsync("/api/sign-in", content);

        Assert.Equal((400, """{"error":"invalidRequest"}"""), (answer.Status, answer.Body));
        Assert.Empty(await accounts.RowsAsync("SELECT email_hash FROM sign_in_attempt"));
    }

    [Fact]
    public async Task Request_over_16_kilobytes_is_refused_and_not_counted()
    {
        await using var accounts = await StartWithUserAsync(postgres);

        var answer = await accounts.NewBrowser().SignInAsync(new string('a', 16 * 1024));

        Assert.Equal(400, answer.Status);
        Assert.Empty(await accounts.RowsAsync("SELECT email_hash FROM sign_in_attempt"));
    }

    private static async Task FailAsync(Browser browser, int times, string email = Email)
    {
        for (var failure = 0; failure < times; failure++)
        {
            var answer = await browser.SignInAsync(WrongPassword, email);
            Assert.Equal((401, Invalid), (answer.Status, answer.Body));
        }
    }

    private sealed class CountingHasher : IPasswordHasher
    {
        private readonly Pbkdf2PasswordHasher _hasher = new();
        private int _checks;

        public int Checks => _checks;

        public string Decoy => _hasher.Decoy;

        public string Hash(string password) => _hasher.Hash(password);

        public bool Verify(string password, string hash)
        {
            Interlocked.Increment(ref _checks);
            return _hasher.Verify(password, hash);
        }
    }
}
