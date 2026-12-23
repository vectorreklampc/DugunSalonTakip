using DugunSalonTakip.Domain.Accounts;
using Xunit;

namespace DugunSalonTakip.Tests;

public class EmailAddressTests
{
    [Theory]
    [InlineData("ayse@salon.com")]
    [InlineData("  AYSE@Salon.COM\t")]
    public void Case_and_outer_spaces_make_no_difference(string text) =>
        Assert.Equal("ayse@salon.com", EmailAddress.Parse(text)?.Value);

    [Theory]
    [InlineData("İLKER.ISIK@SALON.COM")]
    [InlineData("ılker.ısık@salon.com")]
    public void Turkish_dotted_and_dotless_i_are_read_as_i(string text) =>
        Assert.Equal("ilker.isik@salon.com", EmailAddress.Parse(text)?.Value);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ayse")]
    [InlineData("@salon.com")]
    [InlineData("ayse@")]
    [InlineData("ayse@salon@com")]
    [InlineData("ay se@salon.com")]
    [InlineData("ay\0se@salon.com")]
    [InlineData("ayşe@salon.com")]
    public void Text_that_is_no_email_is_refused(string text) => Assert.Null(EmailAddress.Parse(text));

    [Fact]
    public void Longest_accepted_email_has_254_characters()
    {
        const string domain = "@salon.com";

        Assert.NotNull(EmailAddress.Parse(new string('a', 254 - domain.Length) + domain));
        Assert.Null(EmailAddress.Parse(new string('a', 255 - domain.Length) + domain));
    }
}
