namespace DugunSalonTakip.Application.Ports;

internal interface IDatabaseProbe
{
    /// <summary>Completes when the database has answered a query; fails when it has not.</summary>
    Task QueryAsync(CancellationToken cancellationToken);
}
