using System.Collections.Frozen;
using System.Text;

namespace DugunSalonTakip.Domain.Accounts;

public enum PasswordProblem
{
    Length,
    Common,
}

/// <summary>What a password must be, whoever chooses it.</summary>
public static class PasswordRule
{
    private const int MinLength = 12;
    private const int MaxLength = 128;

    private static readonly FrozenSet<string> CommonPasswords = ReadCommonPasswords();

    /// <summary>Null when the password is acceptable.</summary>
    public static PasswordProblem? Check(string password)
    {
        var normalized = Normalize(password);
        if (normalized.EnumerateRunes().Count() is < MinLength or > MaxLength)
        {
            return PasswordProblem.Length;
        }

        return CommonPasswords.Contains(normalized) ? PasswordProblem.Common : null;
    }

    /// <summary>False for text that is broken Unicode; the other members throw on it.</summary>
    public static bool IsReadable(string password)
    {
        try
        {
            Normalize(password);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>One form for the same letters, however the keyboard composes them.</summary>
    public static string Normalize(string password) => password.Normalize(NormalizationForm.FormC);

    private static FrozenSet<string> ReadCommonPasswords()
    {
        using var stream = typeof(PasswordRule).Assembly.GetManifestResourceStream("common-passwords.txt")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd()
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(line => !line.StartsWith('#'))
            .Select(Normalize)
            .ToFrozenSet(StringComparer.OrdinalIgnoreCase);
    }
}
