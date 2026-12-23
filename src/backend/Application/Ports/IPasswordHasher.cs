namespace DugunSalonTakip.Application.Ports;

internal interface IPasswordHasher
{
    /// <summary>A hash no password matches; verifying against it costs as much as against a real one.</summary>
    string Decoy { get; }

    string Hash(string password);

    bool Verify(string password, string hash);
}
