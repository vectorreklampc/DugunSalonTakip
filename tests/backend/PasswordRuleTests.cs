using DugunSalonTakip.Domain.Accounts;
using Xunit;

namespace DugunSalonTakip.Tests;

public class PasswordRuleTests
{
    [Theory]
    [InlineData(11, PasswordProblem.Length)]
    [InlineData(12, null)]
    [InlineData(128, null)]
    [InlineData(129, PasswordProblem.Length)]
    public void Accepts_12_to_128_characters(int length, PasswordProblem? expected) =>
        Assert.Equal(expected, PasswordRule.Check(new string('ş', length)));

    [Theory]
    [InlineData("🎉", 11, PasswordProblem.Length)]
    [InlineData("🎉", 128, null)]
    [InlineData("s\u0327", 11, PasswordProblem.Length)]
    [InlineData("s\u0327", 128, null)]
    public void Length_counts_characters_not_code_units(string character, int count, PasswordProblem? expected) =>
        Assert.Equal(expected, PasswordRule.Check(string.Concat(Enumerable.Repeat(character, count))));

    [Theory]
    [InlineData("123456789012")]
    [InlineData("qwerty123456")]
    [InlineData("QWERTY123456")]
    public void Refuses_well_known_passwords_in_any_case(string password) =>
        Assert.Equal(PasswordProblem.Common, PasswordRule.Check(password));

    [Theory]
    [InlineData("harf yok simge yok")]
    [InlineData("tamamen kucuk harf")]
    [InlineData("907134628051")]
    public void Demands_no_kind_of_character(string password) => Assert.Null(PasswordRule.Check(password));

    [Theory]
    [InlineData("kendi parolam ş🎉", true)]
    [InlineData("kendi parolam \ufffe", false)]
    public void Text_without_a_normal_form_is_not_readable(string password, bool expected) =>
        Assert.Equal(expected, PasswordRule.IsReadable(password));

    [Fact]
    public void Licence_text_of_the_list_is_not_a_password() =>
        Assert.Null(PasswordRule.Check("# Copyright (c) 2018 Daniel Miessler"));
}
