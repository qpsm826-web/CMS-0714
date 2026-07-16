using CMS.API.Security;

namespace CMS.API.Tests.Security;

/// <summary>
/// Unit tests for reading the default password out of the SysConfig 'appConfig' JSON and turning it
/// into the stored hash. This is the pure core of the reset-password flow: PasswordHash becomes
/// SHA-256(defaultPassword). The surrounding SQL (read config, UPDATE, stamp PasswordUpdatedTime)
/// is DB-backed and covered at the endpoint boundary instead.
/// </summary>
public class AppConfigReaderTests
{
    [Fact]
    public void ReadDefaultPassword_ExtractsThePropertyFromTheConfigJson()
    {
        var json = """{ "symmetricSecurityKey": "abc", "defaultPassword": "Cms@Default1" }""";

        Assert.Equal("Cms@Default1", AppConfigReader.ReadDefaultPassword(json));
    }

    [Fact]
    public void ResetHash_IsSha256OfTheConfiguredDefaultPassword()
    {
        const string defaultPassword = "Cms@Default1";
        var json = $$"""{ "defaultPassword": "{{defaultPassword}}" }""";

        // This is exactly what AppUserRepository.ResetPasswordAsync writes to PasswordHash.
        var storedHash = PasswordHasher.Hash(AppConfigReader.ReadDefaultPassword(json));

        Assert.Equal(PasswordHasher.Hash(defaultPassword), storedHash);
        Assert.True(PasswordHasher.Verify(defaultPassword, storedHash));
        // Lowercase 64-char hex SHA-256 digest, matching how AppUser passwords are stored.
        Assert.Matches("^[0-9a-f]{64}$", storedHash);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{}")]                                  // no defaultPassword property
    [InlineData("""{ "defaultPassword": "" }""")]       // present but empty
    [InlineData("not json at all")]
    public void ReadDefaultPassword_MissingOrEmpty_Throws(string configJson)
    {
        Assert.ThrowsAny<Exception>(() => AppConfigReader.ReadDefaultPassword(configJson));
    }
}
