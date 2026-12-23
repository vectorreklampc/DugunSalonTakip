using System.Security.Cryptography;
using DugunSalonTakip.Infrastructure.Accounts;
using Xunit;

namespace DugunSalonTakip.Tests;

public class PasswordHasherTests
{
    private const string Password = "gizli bir parola";

    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Accepts_only_the_password_that_was_hashed()
    {
        var hash = _hasher.Hash(Password);

        Assert.True(_hasher.Verify(Password, hash));
        Assert.False(_hasher.Verify("Gizli bir parola", hash));
        Assert.False(_hasher.Verify("", hash));
    }

    [Fact]
    public void Same_password_gets_a_different_hash_each_time() =>
        Assert.NotEqual(_hasher.Hash(Password), _hasher.Hash(Password));

    [Fact]
    public void Password_typed_in_composed_and_decomposed_letters_is_the_same() =>
        Assert.True(_hasher.Verify("du\u0308g\u0306u\u0308n salonu", _hasher.Hash("düğün salonu")));

    [Fact]
    public void Hash_made_with_fewer_rounds_is_still_verified()
    {
        var salt = "saltsaltsaltsalt"u8.ToArray();
        var key = Rfc2898DeriveBytes.Pbkdf2("password", salt, 1, HashAlgorithmName.SHA512, 32);
        var hash = $"pbkdf2-sha512$1${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";

        Assert.True(_hasher.Verify("password", hash));
        Assert.False(_hasher.Verify("Password", hash));
    }

    [Fact]
    public void Decoy_hash_costs_as_much_as_a_new_hash()
    {
        var decoy = _hasher.Decoy.Split('$');
        var fresh = _hasher.Hash(Password).Split('$');

        Assert.Equal(["pbkdf2-sha512", "210000"], fresh[..2]);
        Assert.Equal(fresh[..2], decoy[..2]);
        Assert.Equal(fresh.Select(part => part.Length), decoy.Select(part => part.Length));
        Assert.False(_hasher.Verify(Password, _hasher.Decoy));
    }
}
