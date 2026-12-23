using DugunSalonTakip.Application.Accounts;
using DugunSalonTakip.Application.Ports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DugunSalonTakip.Application;

/// <summary>The use cases of the API.</summary>
public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services.AddSingleton(provider => new GetSystemStatus(
            provider.GetRequiredService<IDatabaseProbe>(),
            provider.GetRequiredService<ILogger<GetSystemStatus>>()));
}

/// <summary>The use cases of the system operator. The API must not add them (ArchitectureTests).</summary>
public static class AdministrationServices
{
    public static IServiceCollection AddAdministration(this IServiceCollection services) =>
        services
            .AddSingleton(provider => new MigrateDatabase(
                provider.GetRequiredService<ISchemaMigrator>(),
                provider.GetRequiredService<TimeProvider>()))
            .AddSingleton(provider => new CreateUser(
                provider.GetRequiredService<IAccountStore>(),
                provider.GetRequiredService<IPasswordHasher>(),
                provider.GetRequiredService<TimeProvider>()))
            .AddSingleton(provider => new ResetPassword(
                provider.GetRequiredService<IAccountStore>(),
                provider.GetRequiredService<IPasswordHasher>(),
                provider.GetRequiredService<TimeProvider>()));
}
