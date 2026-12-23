using DugunSalonTakip.Application.Ports;
using Microsoft.Extensions.DependencyInjection;

namespace DugunSalonTakip.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString) =>
        services.AddSingleton<IDatabaseProbe>(new PostgresProbe(connectionString));
}
