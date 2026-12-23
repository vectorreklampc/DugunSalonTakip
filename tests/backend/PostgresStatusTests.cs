using Xunit;

namespace DugunSalonTakip.Tests;

[Trait("Category", "Postgres")]
public class PostgresStatusTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private const string Operational = """{"status":"operational"}""";
    private const string Unreachable = """{"status":"databaseUnreachable"}""";

    private static CancellationToken Cancelled => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reports_operational_when_postgres_answers()
    {
        await using var api = await ApiFixture.StartAsync(postgres.Port);

        Assert.Equal(Operational, await api.Client.GetStringAsync("/api/system-status", Cancelled));
    }

    [Fact]
    public async Task Reports_each_change_when_postgres_drops_and_returns()
    {
        using var gate = TcpGate.To(postgres.Port);
        await using var api = await ApiFixture.StartAsync(gate.Port);

        Assert.Equal(Operational, await api.Client.GetStringAsync("/api/system-status", Cancelled));

        gate.Close();
        Assert.Equal(Unreachable, await api.Client.GetStringAsync("/api/system-status", Cancelled));

        gate.Open();
        Assert.Equal(Operational, await api.Client.GetStringAsync("/api/system-status", Cancelled));
    }

    [Fact]
    public async Task Reports_operational_when_postgres_dropped_and_returned_between_checks()
    {
        using var gate = TcpGate.To(postgres.Port);
        await using var api = await ApiFixture.StartAsync(gate.Port);

        Assert.Equal(Operational, await api.Client.GetStringAsync("/api/system-status", Cancelled));

        // No check runs while the database is away, so nothing has met the cut connection yet.
        gate.Close();
        gate.Open();
        Assert.Equal(Operational, await api.Client.GetStringAsync("/api/system-status", Cancelled));
    }

    [Fact]
    public async Task Operational_answer_reveals_nothing_but_the_status()
    {
        await using var api = await ApiFixture.StartAsync(postgres.Port);

        using var response = await api.Client.GetAsync("/api/system-status", Cancelled);

        await SystemStatusApiTests.AssertRevealsOnly(Operational, response);
    }
}
