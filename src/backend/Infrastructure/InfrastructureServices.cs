using DugunSalonTakip.Application.Ports;
using DugunSalonTakip.Infrastructure.Accounts;
using DugunSalonTakip.Infrastructure.Schema;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DugunSalonTakip.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString) =>
        services
            .AddSingleton<IDatabaseProbe>(new PostgresProbe(connectionString))
            // Made by the container, so that the container also closes its connections.
            .AddSingleton(_ => NpgsqlDataSource.Create(connectionString))
            .AddSingleton<ISchemaMigrator, SchemaMigrator>()
            .AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>()
            .AddSingleton<IAccountStore, AccountStore>()
            .AddSingleton<ISessionStore, SessionStore>()
            .AddSingleton<ISignInAttempts, SignInAttempts>();
}
