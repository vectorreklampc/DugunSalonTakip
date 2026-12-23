using Xunit;
using static DugunSalonTakip.Tests.AccountFixture;

namespace DugunSalonTakip.Tests;

[Trait("Category", "Postgres")]
public class PrivacyTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task Passwords_and_personal_data_stay_out_of_answers_and_logs()
    {
        const string resetPassword = "sifirlanan parola";
        const string typedAsEmail = "parola-yanlis-alanda";
        string[] passwords =
            [TemporaryPassword, OwnPassword, WrongPassword, resetPassword, typedAsEmail, "qwerty123456", "kisa-parola"];
        using var log = new CapturedLog();
        using var gate = TcpGate.To(postgres.Port);
        var answers = new List<Answer>();
        var tokens = new List<string>();

        await using (var accounts = await StartAsync(postgres))
        {
            await accounts.CreateUserAsync();
            await accounts.StartApiAsync(gate: gate, log: log);
            var browser = accounts.NewBrowser();

            // Sign-in with the temporary password, refused and accepted new passwords.
            await SendAsync(browser.SignInAsync(TemporaryPassword), 200);
            await SendAsync(browser.SessionAsync(), 403);
            await SendAsync(browser.SetPasswordAsync("kisa-parola"), 400);
            await SendAsync(browser.SetPasswordAsync("qwerty123456"), 400);
            await SendAsync(browser.SetPasswordAsync(TemporaryPassword), 400);
            await SendAsync(browser.SetPasswordAsync(OwnPassword), 204);
            await SendAsync(browser.SessionAsync(), 200);

            // Wrong password, hold, a password typed as the email, a broken body.
            for (var failure = 1; failure <= 6; failure++)
            {
                await SendAsync(accounts.NewBrowser().SignInAsync(WrongPassword), failure < 5 ? 401 : 429);
            }

            await SendAsync(accounts.NewBrowser().SignInAsync(WrongPassword, typedAsEmail), 401);
            await SendAsync(
                browser.PostAsync("/api/sign-in", new StringContent(
                    $$"""{"email":"{{Email}}","password":"{{OwnPassword}}" """, null, "application/json")),
                400);

            // Reset, and a sign-in with the given password.
            await accounts.OperateAsync(resetPassword, "reset-password", "--email", Email);
            await SendAsync(browser.SessionAsync(), 401);
            await SendAsync(browser.SignInAsync(resetPassword), 200);
            await SendAsync(browser.SetPasswordAsync(OwnPassword), 204);

            // The database goes away in the middle.
            gate.Close();
            await SendAsync(accounts.NewBrowser().SignInAsync(OwnPassword), 500);
            await SendAsync(browser.SessionAsync(), 500);

            async Task SendAsync(Task<Answer> request, int expected)
            {
                var answer = await request;
                Assert.Equal(expected, answer.Status);
                answers.Add(answer);
                if (answer.SetCookie is { } cookie)
                {
                    tokens.Add(cookie.Split(';')[0].Split('=')[1]);
                }
            }
        }

        foreach (var answer in answers)
        {
            Assert.All(passwords, password => AssertAbsent(password, answer.ToString()));
        }

        // The log is really there, down to the lowest level, and has seen the errors.
        Assert.Contains("/api/sign-in", log.Text, StringComparison.Ordinal);
        Assert.Contains("Trace ", log.Text, StringComparison.Ordinal);
        Assert.Contains("NpgsqlException", log.Text, StringComparison.Ordinal);
        Assert.NotEmpty(tokens);
        Assert.All(passwords, password => AssertAbsent(password, log.Text));
        Assert.All(tokens, token => AssertAbsent(token, log.Text));
        AssertAbsent(Email, log.Text);
        // The parts of the name without Turkish letters, so that an escaped one is found too.
        AssertAbsent("lmaz", log.Text);
    }

    private static void AssertAbsent(string secret, string text) =>
        Assert.DoesNotContain(secret, text, StringComparison.OrdinalIgnoreCase);
}
