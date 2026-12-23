using System.Security.Cryptography;
using System.Text;

namespace DugunSalonTakip.Infrastructure.Accounts;

internal sealed class SignInAttempts
{
    /// <summary>What was typed as the email is stored only as a hash: it may be anything, a password included.</summary>
    public static byte[] KeyOf(string normalizedEmail) => SHA256.HashData(Encoding.UTF8.GetBytes(normalizedEmail));
}
