using DugunSalonTakip.Application;
using DugunSalonTakip.Application.Accounts;
using DugunSalonTakip.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace DugunSalonTakip.Operator;

/// <summary>The system operator's tool, and its composition root.</summary>
internal static class OperatorHost
{
    private const int Done = 0;
    private const int Refused = 1;
    private const int WrongUsage = 2;

    private const string Usage =
        """
        Kullanım:
          migrate
          create-user --email <e-posta> --name <ad soyad>
          reset-password --email <e-posta>
        Parola argüman olarak verilmez; komut onu sorar.
        """;

    private const string PasswordLength = "Parola 12–128 karakter olmalı.";
    private const string PasswordCommon = "Bu parola çok yaygın, başka bir parola seçin.";

    public static async Task<int> RunAsync(
        string[] args, string? connectionString, Func<string> askPassword, TextWriter output, TimeProvider clock)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            await output.WriteLineAsync("ConnectionStrings__Database ortam değişkeni boş.");
            return WrongUsage;
        }

        await using var services = new ServiceCollection()
            .AddSingleton(clock)
            .AddAdministration()
            .AddInfrastructure(connectionString)
            .BuildServiceProvider();

        try
        {
            var (exitCode, message) = args switch
            {
                ["migrate"] => await MigrateAsync(services),
                ["create-user", "--email", var email, "--name", var name] =>
                    await CreateUserAsync(services, email, name, askPassword()),
                ["reset-password", "--email", var email] => await ResetPasswordAsync(services, email, askPassword()),
                _ => (WrongUsage, Usage),
            };
            await output.WriteLineAsync(message);
            return exitCode;
        }
        catch (Exception error)
        {
            await output.WriteLineAsync($"İşlem tamamlanamadı: {error.Message}");
            return Refused;
        }
    }

    private static async Task<(int ExitCode, string Message)> MigrateAsync(IServiceProvider services) =>
        await services.GetRequiredService<MigrateDatabase>().ExecuteAsync() is var steps and > 0
            ? (Done, $"Veritabanı güncellendi ({steps} adım).")
            : (Done, "Veritabanı zaten güncel.");

    private static async Task<(int ExitCode, string Message)> CreateUserAsync(
        IServiceProvider services, string email, string name, string password) =>
        await services.GetRequiredService<CreateUser>().ExecuteAsync(email, name, password) switch
        {
            CreateUserResult.Created => (Done, "Kullanıcı açıldı. İlk girişte yeni parola belirleyecek."),
            CreateUserResult.InvalidEmail => (Refused, "E-posta geçersiz."),
            CreateUserResult.InvalidName => (Refused, "Ad soyad 1–100 karakter olmalı."),
            CreateUserResult.PasswordLength => (Refused, PasswordLength),
            CreateUserResult.PasswordCommon => (Refused, PasswordCommon),
            CreateUserResult.EmailTaken => (Refused, "Bu e-postayla bir kullanıcı zaten var."),
            var other => throw new InvalidOperationException($"Unknown result: {other}"),
        };

    private static async Task<(int ExitCode, string Message)> ResetPasswordAsync(
        IServiceProvider services, string email, string password) =>
        await services.GetRequiredService<ResetPassword>().ExecuteAsync(email, password) switch
        {
            ResetPasswordResult.Reset => (Done, "Parola sıfırlandı. Kullanıcı ilk girişte yeni parola belirleyecek."),
            ResetPasswordResult.PasswordLength => (Refused, PasswordLength),
            ResetPasswordResult.PasswordCommon => (Refused, PasswordCommon),
            ResetPasswordResult.UnknownEmail => (Refused, "Bu e-postayla bir kullanıcı yok."),
            var other => throw new InvalidOperationException($"Unknown result: {other}"),
        };
}
