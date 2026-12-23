using DugunSalonTakip.Application.Ports;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static DugunSalonTakip.Tests.AccountFixture;

namespace DugunSalonTakip.Tests;

[Trait("Category", "Postgres")]
public class OperatorTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private const string Users = "SELECT email, full_name, password_is_temporary FROM app_user ORDER BY email";

    [Fact]
    public async Task Created_user_is_stored_in_one_spelling_with_a_temporary_password()
    {
        await using var accounts = await StartAsync(postgres);

        await accounts.CreateUserAsync(email: "  AYSE.Yilmaz@Salon.example ", name: "  Ayşe Yılmaz ");

        Assert.Equal([$"{Email}|{FullName}|True"], await accounts.RowsAsync(Users));
    }

    [Fact]
    public async Task Created_user_signs_in_with_the_given_password()
    {
        await using var accounts = await StartAsync(postgres);
        await accounts.StartApiAsync();
        await accounts.CreateUserAsync();

        var answer = await accounts.NewBrowser().SignInAsync(TemporaryPassword);

        Assert.Equal((200, """{"passwordChangeRequired":true}"""), (answer.Status, answer.Body));
    }

    [Fact]
    public async Task Reset_ends_sessions_lifts_the_hold_and_makes_the_password_temporary()
    {
        const string resetPassword = "sifirlanan parola";
        await using var accounts = await StartWithUserAsync(postgres);
        await accounts.CreateUserWithOwnPasswordAsync("mehmet@salon.example");
        var stranger = await accounts.NewSignedInBrowserAsync(email: "mehmet@salon.example");
        var open = await accounts.NewSignedInBrowserAsync();
        var alsoOpen = await accounts.NewSignedInBrowserAsync();
        for (var failure = 0; failure < 5; failure++)
        {
            await accounts.NewBrowser().SignInAsync(WrongPassword);
        }

        Assert.Equal(429, (await accounts.NewBrowser().SignInAsync(OwnPassword)).Status);

        await accounts.OperateAsync(resetPassword, "reset-password", "--email", Email);

        Assert.Equal(401, (await open.SessionAsync()).Status);
        Assert.Equal(401, (await alsoOpen.SessionAsync()).Status);
        Assert.Equal(200, (await stranger.SessionAsync()).Status);
        Assert.Equal(401, (await accounts.NewBrowser().SignInAsync(OwnPassword)).Status);
        var browser = accounts.NewBrowser();
        Assert.Equal("""{"passwordChangeRequired":true}""", (await browser.SignInAsync(resetPassword)).Body);
        Assert.Equal(403, (await browser.SessionAsync()).Status);
    }

    [Fact]
    public async Task Sign_in_verified_before_a_reset_opens_no_session()
    {
        var hasher = new PausingHasher();
        await using var accounts = await StartWithUserAsync(
            postgres, services => services.AddSingleton<IPasswordHasher>(hasher));

        var answer = await hasher.PauseAsync(
            () => accounts.NewBrowser().SignInAsync(OwnPassword),
            () => accounts.OperateAsync("sifirlanan parola", "reset-password", "--email", Email));

        Assert.Equal((401, """{"error":"invalidCredentials"}"""), (answer.Status, answer.Body));
        Assert.Null(answer.SetCookie);
        Assert.Empty(await accounts.RowsAsync("SELECT user_id FROM user_session"));
    }

    [Theory]
    [InlineData(Email)]
    [InlineData(" AYSE.YILMAZ@SALON.EXAMPLE ")]
    [InlineData("ayse.yılmaz@salon.example")]
    public async Task Same_email_in_another_spelling_is_refused(string spelling)
    {
        await using var accounts = await StartAsync(postgres);
        await accounts.CreateUserAsync();

        var run = await accounts.TryOperateAsync(
            "baska bir parola", "create-user", "--email", spelling, "--name", "Başka Biri");

        Assert.Equal(1, run.ExitCode);
        Assert.Contains("zaten", run.Output, StringComparison.Ordinal);
        Assert.Equal([$"{Email}|{FullName}|True"], await accounts.RowsAsync(Users));
        Assert.Single(await accounts.RowsAsync("SELECT id FROM audit_entry"));
    }

    [Theory]
    [InlineData("onbir harfl", "12–128 karakter")]
    [InlineData("qwerty123456", "çok yaygın")]
    [InlineData("", "12–128 karakter")]
    public async Task Password_outside_the_rule_is_refused(string password, string reason)
    {
        await using var accounts = await StartAsync(postgres);

        var created = await accounts.TryOperateAsync(password, "create-user", "--email", Email, "--name", FullName);
        Assert.Equal(1, created.ExitCode);
        Assert.Contains(reason, created.Output, StringComparison.Ordinal);
        Assert.Empty(await accounts.RowsAsync(Users));

        await accounts.CreateUserAsync();
        var before = await accounts.RowsAsync("SELECT password_hash FROM app_user");
        var reset = await accounts.TryOperateAsync(password, "reset-password", "--email", Email);
        Assert.Equal(1, reset.ExitCode);
        Assert.Contains(reason, reset.Output, StringComparison.Ordinal);
        Assert.Equal(before, await accounts.RowsAsync("SELECT password_hash FROM app_user"));
        Assert.Single(await accounts.RowsAsync("SELECT id FROM audit_entry"));
    }

    [Theory]
    [InlineData("salon.example", FullName)]
    [InlineData(Email, "   ")]
    [InlineData(Email, "Ayşe\nYılmaz")]
    public async Task User_without_a_usable_email_and_name_is_refused(string email, string name)
    {
        await using var accounts = await StartAsync(postgres);

        var run = await accounts.TryOperateAsync(TemporaryPassword, "create-user", "--email", email, "--name", name);

        Assert.Equal(1, run.ExitCode);
        Assert.Empty(await accounts.RowsAsync(Users));
    }

    [Fact]
    public async Task Each_operation_leaves_a_trace_without_the_password()
    {
        await using var accounts = await StartAsync(postgres);
        await accounts.CreateUserAsync();
        accounts.Clock.Advance(TimeSpan.FromHours(1));
        await accounts.OperateAsync("sifirlanan parola", "reset-password", "--email", Email.ToUpperInvariant());

        // Every column of the trace is read here: a new one that could hold a password would show.
        Assert.Equal(
            [
                $"1|2027-01-15 09:00:00|user-created|{Email}",
                $"2|2027-01-15 10:00:00|password-reset|{Email}",
            ],
            await accounts.RowsAsync(
                """
                SELECT entry.id, entry.happened_at, entry.operation, app_user.email
                FROM audit_entry AS entry JOIN app_user ON app_user.id = entry.user_id ORDER BY entry.id
                """));
        Assert.Equal(
            ["happened_at", "id", "operation", "user_id"],
            await accounts.RowsAsync(
                "SELECT column_name FROM information_schema.columns WHERE table_name = 'audit_entry' ORDER BY 1"));
    }

    [Fact]
    public async Task Reset_for_an_unknown_email_changes_nothing()
    {
        await using var accounts = await StartAsync(postgres);

        var run = await accounts.TryOperateAsync(TemporaryPassword, "reset-password", "--email", Email);

        Assert.Equal(1, run.ExitCode);
        Assert.Empty(await accounts.RowsAsync("SELECT id FROM audit_entry"));
    }

    [Fact]
    public async Task Migrating_again_or_at_the_same_time_keeps_the_schema_and_the_data()
    {
        await using var accounts = await StartAsync(postgres);
        await accounts.CreateUserAsync();

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => accounts.OperateAsync("", "migrate")));

        Assert.Equal([$"{Email}|{FullName}|True"], await accounts.RowsAsync(Users));
        Assert.Equal(["1"], await accounts.RowsAsync("SELECT version FROM schema_version"));
    }

    [Theory]
    [InlineData]
    [InlineData("create-user", "--email", Email)]
    [InlineData("create-user", "--email", Email, "--name", FullName, "--password", TemporaryPassword)]
    [InlineData("reset-password")]
    public async Task Unknown_arguments_explain_the_usage(params string[] arguments)
    {
        await using var accounts = await StartAsync(postgres);

        var run = await accounts.TryOperateAsync(TemporaryPassword, arguments);

        Assert.Equal(2, run.ExitCode);
        Assert.Contains("create-user --email", run.Output, StringComparison.Ordinal);
        Assert.Empty(await accounts.RowsAsync(Users));
    }
}
