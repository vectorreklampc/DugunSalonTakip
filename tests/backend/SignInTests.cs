using DugunSalonTakip.Application.Accounts;
using DugunSalonTakip.Application.Ports;
using DugunSalonTakip.Domain.Accounts;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DugunSalonTakip.Tests;

public class SignInTests
{
    private const string Known = "ayse@salon.example";

    private readonly Fakes _fakes = new();

    [Theory]
    [InlineData(Known)]
    [InlineData("kimse@salon.example")]
    [InlineData("e-posta degil")]
    [InlineData("nul\0@salon.example")]
    public async Task Unknown_email_costs_one_password_check_like_a_known_one(string email)
    {
        var result = await SignIn().ExecuteAsync(email, "yanlis", CancellationToken.None);

        Assert.Equal(SignInStatus.InvalidCredentials, result.Status);
        Assert.Equal([email == Known ? "hash of dogru" : "decoy"], _fakes.VerifiedAgainst);
    }

    [Fact]
    public async Task Held_email_costs_no_password_check()
    {
        _fakes.Attempt = new SignInAttempt(Admitted: false, HeldIfWrong: true);

        var result = await SignIn().ExecuteAsync(Known, "dogru", CancellationToken.None);

        Assert.Equal(SignInStatus.TooManyAttempts, result.Status);
        Assert.Empty(_fakes.VerifiedAgainst);
    }

    [Fact]
    public async Task Failed_cleanup_does_not_break_the_sign_in()
    {
        _fakes.CleanupError = new InvalidOperationException("The database went away.");

        var result = await SignIn().ExecuteAsync(Known, "dogru", CancellationToken.None);

        Assert.Equal(SignInStatus.Opened, result.Status);
        Assert.Equal(43, result.Token.Length);
    }

    private SignIn SignIn() =>
        new(_fakes, _fakes, _fakes, _fakes, new ManualClock(), NullLogger<SignIn>.Instance);

    /// <summary>One known user; every store works in memory.</summary>
    private sealed class Fakes : IAccountStore, ISessionStore, ISignInAttempts, IPasswordHasher
    {
        public List<string> VerifiedAgainst { get; } = [];

        public SignInAttempt Attempt { get; set; } = new(Admitted: true, HeldIfWrong: false);

        public Exception? CleanupError { get; set; }

        public string Decoy => "decoy";

        public string Hash(string password) => $"hash of {password}";

        public bool Verify(string password, string hash)
        {
            VerifiedAgainst.Add(hash);
            return hash == Hash(password);
        }

        public Task<Credentials?> FindAsync(EmailAddress email, CancellationToken cancellationToken) =>
            Task.FromResult(email.Value == Known ? new Credentials(Guid.Empty, Hash("dogru"), false) : null);

        public Task<SignInAttempt> BeginAsync(string email, DateTimeOffset now, CancellationToken cancellationToken) =>
            Task.FromResult(Attempt);

        public Task<bool> OpenAsync(NewSession session, DateTimeOffset now, CancellationToken cancellationToken) =>
            Task.FromResult(true);

        public Task RemoveExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
            CleanupError is null ? Task.CompletedTask : Task.FromException(CleanupError);

        public Task<bool> CreateAsync(
            EmailAddress email, string fullName, string passwordHash, DateTimeOffset now, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> ResetPasswordAsync(
            EmailAddress email, string passwordHash, DateTimeOffset now, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Credentials?> FindAsync(Guid userId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> ReplaceTemporaryPasswordAsync(
            Credentials verified, string passwordHash, string keptToken, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ActiveSession?> UseAsync(string token, DateTimeOffset now, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task EndAsync(string token, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
