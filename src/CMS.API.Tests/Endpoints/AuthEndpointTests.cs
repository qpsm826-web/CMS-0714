using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using CMS.API.Models;
using CMS.API.Security;
using Microsoft.IdentityModel.Tokens;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>End-to-end tests of POST /api/auth/login: credential checks and the issued JWT.</summary>
public class AuthEndpointTests : IClassFixture<AppRoleApiFactory>
{
    // 32-byte secret — long enough for HMAC-SHA256 signing.
    private const string Secret = "test-signing-secret-0123456789abcdef";

    private readonly AppRoleApiFactory _factory;
    private readonly HttpClient _client;

    public AuthEndpointTests(AppRoleApiFactory factory)
    {
        _factory = factory;
        _factory.Auth.Reset();
        _client = factory.CreateClient();
    }

    private static AppUserCredential ActiveHelen(string password) => new()
    {
        UserId = "helen",
        UserName = "Helen Chen",
        IsActive = true,
        PasswordHash = PasswordHasher.Hash(password)
    };

    [Fact]
    public async Task Login_ValidActiveUser_Returns200WithProfileAndToken()
    {
        _factory.Auth.Setup(r => r.GetCredentialAsync("helen")).ReturnsAsync(ActiveHelen("pa55word"));
        _factory.Auth.Setup(r => r.GetRoleIdsAsync("helen")).ReturnsAsync(["Admin", "Editor"]);
        _factory.Auth.Setup(r => r.GetSigningSecretAsync()).ReturnsAsync(Secret);

        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { UserId = "helen", Password = "pa55word" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        Assert.Equal("helen", body!.UserId);
        Assert.Equal("Helen Chen", body.UserName);
        Assert.False(string.IsNullOrWhiteSpace(body.AccessToken));
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        _factory.Auth.Setup(r => r.GetCredentialAsync("helen")).ReturnsAsync(ActiveHelen("correct"));

        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { UserId = "helen", Password = "wrong" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_UnknownUserId_Returns401()
    {
        _factory.Auth.Setup(r => r.GetCredentialAsync("ghost")).ReturnsAsync((AppUserCredential?)null);

        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { UserId = "ghost", Password = "whatever" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_InactiveUser_Returns401()
    {
        var frozen = ActiveHelen("pa55word");
        frozen.IsActive = false;
        _factory.Auth.Setup(r => r.GetCredentialAsync("helen")).ReturnsAsync(frozen);

        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { UserId = "helen", Password = "pa55word" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_Failure_DoesNotIssueTokenOrRevealReason()
    {
        _factory.Auth.Setup(r => r.GetCredentialAsync("helen")).ReturnsAsync(ActiveHelen("correct"));

        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { UserId = "helen", Password = "wrong" });

        var raw = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("accessToken", raw, StringComparison.OrdinalIgnoreCase);
        // The generic message must not name which check failed.
        Assert.DoesNotContain("password", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("inactive", raw, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_Success_NeverExposesPasswordHash()
    {
        _factory.Auth.Setup(r => r.GetCredentialAsync("helen")).ReturnsAsync(ActiveHelen("pa55word"));
        _factory.Auth.Setup(r => r.GetRoleIdsAsync("helen")).ReturnsAsync([]);
        _factory.Auth.Setup(r => r.GetSigningSecretAsync()).ReturnsAsync(Secret);

        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { UserId = "helen", Password = "pa55word" });

        var raw = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("PasswordHash", raw, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_Token_CarriesUserAndRoleClaims()
    {
        _factory.Auth.Setup(r => r.GetCredentialAsync("helen")).ReturnsAsync(ActiveHelen("pa55word"));
        _factory.Auth.Setup(r => r.GetRoleIdsAsync("helen")).ReturnsAsync(["Admin", "Editor"]);
        _factory.Auth.Setup(r => r.GetSigningSecretAsync()).ReturnsAsync(Secret);

        var body = await LoginOk();
        var token = new JwtSecurityTokenHandler().ReadJwtToken(body.AccessToken);

        Assert.Equal("helen", token.Claims.Single(c => c.Type == "userId").Value);
        Assert.Equal("Helen Chen", token.Claims.Single(c => c.Type == "userName").Value);

        var roles = token.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value).ToList();
        Assert.Equal(["Admin", "Editor"], roles);
    }

    [Fact]
    public async Task Login_Token_ExpiresIn24Hours()
    {
        _factory.Auth.Setup(r => r.GetCredentialAsync("helen")).ReturnsAsync(ActiveHelen("pa55word"));
        _factory.Auth.Setup(r => r.GetRoleIdsAsync("helen")).ReturnsAsync([]);
        _factory.Auth.Setup(r => r.GetSigningSecretAsync()).ReturnsAsync(Secret);

        var body = await LoginOk();
        var token = new JwtSecurityTokenHandler().ReadJwtToken(body.AccessToken);

        var lifetime = token.ValidTo - token.ValidFrom;
        Assert.Equal(TimeSpan.FromHours(24), lifetime);

        // And the token expires roughly 24h from now (allow a minute of clock/processing slack).
        var expectedExpiry = DateTime.UtcNow.AddHours(24);
        Assert.True((token.ValidTo - expectedExpiry).Duration() < TimeSpan.FromMinutes(1),
            $"Expected expiry near {expectedExpiry:o}, got {token.ValidTo:o}");
    }

    [Fact]
    public async Task Login_Token_IsSignedWithConfiguredSecret()
    {
        _factory.Auth.Setup(r => r.GetCredentialAsync("helen")).ReturnsAsync(ActiveHelen("pa55word"));
        _factory.Auth.Setup(r => r.GetRoleIdsAsync("helen")).ReturnsAsync([]);
        _factory.Auth.Setup(r => r.GetSigningSecretAsync()).ReturnsAsync(Secret);

        var body = await LoginOk();

        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = false,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret)),
            ValidateIssuerSigningKey = true
        };

        // Throws SecurityTokenException if the signature does not match the secret.
        new JwtSecurityTokenHandler().ValidateToken(body.AccessToken, parameters, out _);
    }

    [Fact]
    public async Task Login_MissingFields_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new { userId = "", password = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<LoginResponse> LoginOk()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { UserId = "helen", Password = "pa55word" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        return body!;
    }
}
