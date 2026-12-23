using System.Diagnostics;
using DugunSalonTakip.Application;
using DugunSalonTakip.Application.Ports;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DugunSalonTakip.Tests;

public class GetSystemStatusTests
{
    [Fact]
    public async Task Asks_the_database_again_on_every_check()
    {
        var answers = new Queue<Func<Task>>(
        [
            () => Task.CompletedTask,
            () => throw new InvalidOperationException("down"),
            () => Task.FromException(new TimeoutException()),
            () => Task.CompletedTask,
        ]);
        var query = Query(_ => answers.Dequeue()());

        Assert.Equal(SystemStatus.Operational, await query.ExecuteAsync());
        Assert.Equal(SystemStatus.DatabaseUnreachable, await query.ExecuteAsync());
        Assert.Equal(SystemStatus.DatabaseUnreachable, await query.ExecuteAsync());
        Assert.Equal(SystemStatus.Operational, await query.ExecuteAsync());
    }

    [Fact]
    public async Task Returns_on_time_when_the_probe_ignores_cancellation_and_blocks()
    {
        using var testEnds = new ManualResetEventSlim();
        var query = Query(_ =>
        {
            testEnds.Wait(CancellationToken.None);
            return Task.CompletedTask;
        });

        var watch = Stopwatch.StartNew();
        var status = await query.ExecuteAsync();
        watch.Stop();
        testEnds.Set();

        Assert.Equal(SystemStatus.DatabaseUnreachable, status);
        Assert.InRange(watch.Elapsed.TotalSeconds, 2.9, 4.9);
    }

    private static GetSystemStatus Query(Func<CancellationToken, Task> probe) =>
        new(new Probe(probe), NullLogger<GetSystemStatus>.Instance);

    private sealed class Probe(Func<CancellationToken, Task> query) : IDatabaseProbe
    {
        public Task QueryAsync(CancellationToken cancellationToken) => query(cancellationToken);
    }
}
