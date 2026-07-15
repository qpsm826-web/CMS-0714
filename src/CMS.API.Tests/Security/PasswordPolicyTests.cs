using CMS.API.Security;

namespace CMS.API.Tests.Security;

/// <summary>
/// Unit tests for the new-password complexity policy: length >= 8 AND at least 3 of the 4
/// character classes (uppercase, lowercase, digit, symbol).
/// </summary>
public class PasswordPolicyTests
{
    [Theory]
    [InlineData("Abcde1!")]   // 7 chars — one short, even with 4 classes
    [InlineData("Ab1!")]      // 4 chars
    [InlineData("")]          // empty
    public void IsCompliant_RejectsPasswordsShorterThanEight(string password)
    {
        Assert.False(PasswordPolicy.IsCompliant(password));
    }

    [Theory]
    [InlineData("abcdefgh")]     // lowercase only            -> 1 class
    [InlineData("ABCDEFGH")]     // uppercase only            -> 1 class
    [InlineData("12345678")]     // digits only               -> 1 class
    [InlineData("!!!!!!!!")]     // symbols only              -> 1 class
    [InlineData("abcdefg1")]     // lowercase + digit         -> 2 classes
    [InlineData("Abcdefgh")]     // upper + lower             -> 2 classes
    [InlineData("abcdefg!")]     // lowercase + symbol        -> 2 classes
    public void IsCompliant_RejectsFewerThanThreeCharacterClasses(string password)
    {
        Assert.False(PasswordPolicy.IsCompliant(password));
    }

    [Theory]
    [InlineData("Abcdefg1")]     // upper + lower + digit     -> 3 classes
    [InlineData("Abcdefg!")]     // upper + lower + symbol    -> 3 classes
    [InlineData("abcdef1!")]     // lower + digit + symbol    -> 3 classes
    [InlineData("Abcde12!")]     // all four                  -> 4 classes
    [InlineData("VeryLongButSimple123")] // upper + lower + digit
    public void IsCompliant_AcceptsEightPlusCharsWithThreeOrMoreClasses(string password)
    {
        Assert.True(PasswordPolicy.IsCompliant(password));
    }

    [Fact]
    public void IsCompliant_NullIsRejected()
    {
        Assert.False(PasswordPolicy.IsCompliant(null));
    }
}
