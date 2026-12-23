using Xunit;
using static DugunSalonTakip.Tests.AccountFixture;

namespace DugunSalonTakip.Tests;

[Trait("Category", "Postgres")]
public class SessionApiTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task Session_ends_eight_hours_after_the_last_request()
    {
        await using var accounts = await StartWithUserAsync(postgres);
        var browser = await accounts.NewSignedInBrowserAsync();

        accounts.Clock.Advance(TimeSpan.FromHours(8) - TimeSpan.FromSeconds(1));
        Assert.Equal(200, (await browser.SessionAsync()).Status);

        accounts.Clock.Advance(TimeSpan.FromHours(8) - TimeSpan.FromSeconds(1));
        Assert.Equal(200, (await browser.SessionAsync()).Status);

        accounts.Clock.Advance(TimeSpan.FromHours(8));
        await AssertEndedAsync(browser);
    }

    [Fact]
    public async Task Session_in_constant_use_ends_seven_days_after_sign_in()
    {
        await using var accounts = await StartWithUserAsync(postgres);
        var browser = await accounts.NewSignedInBrowserAsync();

        for (var hour = 7; hour < 7 * 24; hour += 7)
        {
            accounts.Clock.Advance(TimeSpan.FromHours(7));
            Assert.Equal(200, (await browser.SessionAsync()).Status);
        }

        accounts.Clock.Advance(TimeSpan.FromHours(7) - TimeSpan.FromSeconds(1));
        Assert.Equal(200, (await browser.SessionAsync()).Status);

        accounts.Clock.Advance(TimeSpan.FromSeconds(1));
        await AssertEndedAsync(browser);
    }

    [Fact]
    public async Task Sign_out_ends_only_that_session()
    {
        await using var accounts = await StartWithUserAsync(postgres);
        var browser = await accounts.NewSignedInBrowserAsync();
        var other = await accounts.NewSignedInBrowserAsync();
        var cookie = browser.Cookie;

        var answer = await browser.SignOutAsync();

        Assert.Equal((204, ""), (answer.Status, answer.Body));
        Assert.Null(browser.Cookie);
        // The server ended the session: the cookie is of no use to someone who kept it.
        browser.Cookie = cookie;
        await AssertEndedAsync(browser);
        Assert.Equal(200, (await other.SessionAsync()).Status);
    }

    [Fact]
    public async Task Made_up_cookie_is_denied_like_no_cookie()
    {
        await using var accounts = await StartWithUserAsync(postgres);
        var browser = await accounts.NewSignedInBrowserAsync();
        var name = browser.Cookie!.Split('=')[0];

        foreach (var value in new[] { "", "x", new string('A', 43), "%00", "' OR 1=1 --" })
        {
            browser.Cookie = $"{name}={value}";
            await AssertEndedAsync(browser);
        }
    }

    [Fact]
    public async Task Status_answers_with_a_session_cookie_while_the_database_is_down()
    {
        await using var accounts = await StartAsync(postgres);
        await accounts.CreateUserWithOwnPasswordAsync();
        using var gate = TcpGate.To(postgres.Port);
        await accounts.StartApiAsync(gate: gate);
        var browser = await accounts.NewSignedInBrowserAsync();

        gate.Close();

        var status = await browser.SendAsync(HttpMethod.Get, "/api/system-status");
        Assert.Equal((200, """{"status":"databaseUnreachable"}"""), (status.Status, status.Body));
        var session = await browser.SessionAsync();
        Assert.Equal((500, ""), (session.Status, session.Body));
    }

    private static async Task AssertEndedAsync(Browser browser)
    {
        var answer = await browser.SessionAsync();
        Assert.Equal((401, ""), (answer.Status, answer.Body));
    }
}
