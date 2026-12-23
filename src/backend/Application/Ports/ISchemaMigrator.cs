namespace DugunSalonTakip.Application.Ports;

internal interface ISchemaMigrator
{
    /// <summary>Brings the database to the newest schema; the answer is how many steps that took.</summary>
    Task<int> MigrateAsync(DateTimeOffset now, CancellationToken cancellationToken);
}
