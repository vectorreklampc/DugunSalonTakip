using DugunSalonTakip.Application.Ports;
using Microsoft.Extensions.Logging;

namespace DugunSalonTakip.Application;

/// <summary>Tells whether the system works, from an answer the database gives to this very call.</summary>
public sealed partial class GetSystemStatus
{
    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(3);

    private readonly IDatabaseProbe _probe;
    private readonly ILogger<GetSystemStatus> _logger;

    internal GetSystemStatus(IDatabaseProbe probe, ILogger<GetSystemStatus> logger)
    {
        _probe = probe;
        _logger = logger;
    }

    public async Task<SystemStatus> ExecuteAsync()
    {
        try
        {
            // The wait ends on time by itself: a driver may be slow to honour cancellation, or block its thread.
            await Task.Run(QueryAsync).WaitAsync(TimeLimit);
            return SystemStatus.Operational;
        }
        catch (Exception error)
        {
            LogUnreachable(error);
            return SystemStatus.DatabaseUnreachable;
        }
    }

    private async Task QueryAsync()
    {
        using var limit = new CancellationTokenSource(TimeLimit);
        await _probe.QueryAsync(limit.Token);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The database did not answer the status query.")]
    private partial void LogUnreachable(Exception error);
}
