using System.Globalization;
using System.Security.Cryptography;
using DugunSalonTakip.Application.Ports;
using DugunSalonTakip.Domain.Accounts;

namespace DugunSalonTakip.Infrastructure.Accounts;

/// <summary>
/// PBKDF2-HMAC-SHA512. The hash is "pbkdf2-sha512$rounds$salt$key", so the rounds can be raised later without
/// breaking the passwords that exist.
/// </summary>
internal sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const string Scheme = "pbkdf2-sha512";
    private const int Rounds = 210_000;
    private const int SaltBytes = 16;
    private const int KeyBytes = 32;

    public Pbkdf2PasswordHasher() => Decoy = Hash(Convert.ToBase64String(RandomNumberGenerator.GetBytes(KeyBytes)));

    public string Decoy { get; }

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var key = Derive(password, salt, Rounds, KeyBytes);
        return string.Create(
            CultureInfo.InvariantCulture, $"{Scheme}${Rounds}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}");
    }

    public bool Verify(string password, string hash)
    {
        if (hash.Split('$') is not [Scheme, var rounds, var salt, var expected])
        {
            throw new FormatException("The stored password hash has an unknown form.");
        }

        var key = Convert.FromBase64String(expected);
        var actual = Derive(
            password, Convert.FromBase64String(salt), int.Parse(rounds, CultureInfo.InvariantCulture), key.Length);
        return CryptographicOperations.FixedTimeEquals(actual, key);
    }

    private static byte[] Derive(string password, byte[] salt, int rounds, int length) =>
        Rfc2898DeriveBytes.Pbkdf2(PasswordRule.Normalize(password), salt, rounds, HashAlgorithmName.SHA512, length);
}
