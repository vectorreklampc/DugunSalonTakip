using DugunSalonTakip.Application.Ports;

namespace DugunSalonTakip.Application;

/// <summary>Brings the database to the newest schema. Running it again changes nothing.</summary>
public sealed class MigrateDatabase
{
    private readonly ISchemaMigrator _migrator;
    private readonly TimeProvider _clock;

    internal MigrateDatabase(ISchemaMigrator migrator, TimeProvider clock)
    {
        _migrator = migrator;
        _clock = clock;
    }

    /// <summary>The answer is how many steps were applied.</summary>
    public Task<int> ExecuteAsync(CancellationToken cancellationToken = default) =>
        _migrator.MigrateAsync(_clock.GetUtcNow(), cancellationToken);
}
