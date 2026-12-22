using DugunSalonTakip.Application;

namespace DugunSalonTakip.Api;

internal static class SystemStatusEndpoint
{
    public static void MapSystemStatus(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/system-status", async (GetSystemStatus getSystemStatus, HttpResponse response) =>
        {
            var status = await getSystemStatus.ExecuteAsync();
            response.Headers.CacheControl = "no-store";
            return new Answer(status == SystemStatus.Operational ? "operational" : "databaseUnreachable");
        }).AllowAnonymous();

    private sealed record Answer(string Status);
}
