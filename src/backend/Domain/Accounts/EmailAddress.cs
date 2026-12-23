namespace DugunSalonTakip.Domain.Accounts;

/// <summary>An email in the one spelling that identifies a user: ASCII, lower case, no outer spaces.</summary>
public sealed record EmailAddress
{
    private const int MaxLength = 254;

    private EmailAddress(string value) => Value = value;

    public string Value { get; }

    /// <summary>Null when the text is no email.</summary>
    public static EmailAddress? Parse(string text)
    {
        var value = Normalize(text);
        var at = value.IndexOf('@', StringComparison.Ordinal);

        return at > 0 && at < value.Length - 1 && at == value.LastIndexOf('@')
            && value.Length <= MaxLength
            && value.All(character => character is > ' ' and <= '~')
                ? new EmailAddress(value)
                : null;
    }

    /// <summary>
    /// The spelling to compare by, also for text that is no email. A Turkish keyboard writes i and I as two letters
    /// each; an email has only one.
    /// </summary>
    public static string Normalize(string text) =>
        text.Trim().Replace('İ', 'i').Replace('ı', 'i').ToLowerInvariant();
}
