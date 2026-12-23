using DugunSalonTakip.Application.Ports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DugunSalonTakip.Application;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services.AddSingleton(provider => new GetSystemStatus(
            provider.GetRequiredService<IDatabaseProbe>(),
            provider.GetRequiredService<ILogger<GetSystemStatus>>()));
}
