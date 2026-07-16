using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CMS.API.Models;
using CMS.API.Security;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>
/// End-to-end tests of the global authorization wiring: protected endpoints demand a valid
/// bearer token (401 without one, 200 with one), while AuthController stays anonymous.
/// </summary>
public class AuthorizationEndpointTests : IClassFixture<SecuredApiFactory>
{
    // 32-byte secret — long enough for HMAC-SHA256 signing/validation.
    private const string Secret = "test-signing-secret-0123456789abcdef";
    private const string WrongSecret = "another-secret-that-will-not-validate-x";

    private readonly SecuredApiFactory _factory;
    private readonly HttpClient _client;

    public AuthorizationEndpointTests(SecuredApiFactory factory)
    {
        _factory = factory;
        _factory.Auth.Reset();
        _factory.AppRoles.Reset();
        // The signing key is resolved from the (mocked) repository during token validation.
        _factory.Auth.Setup(r => r.GetSigningSecretAsync()).ReturnsAsync(Secret);
        _client = factory.CreateClient();
    }

    private static string ValidToken(string secret = Secret) =>
        JwtTokenGenerator.Generate(secret, "helen", "Helen Chen", ["Admin"]);

    private static string NonAdminToken() =>
        JwtTokenGenerator.Generate(Secret, "bob", "Bob Lin", ["User"]);

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/approles");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>The PDF export must not become an anonymous leak of course data — the
    /// global fallback policy covers it like every other endpoint. (This factory keeps
    /// the real policy; AppRoleApiFactory nulls it, so a 401 test there would be a no-op.)</summary>
    [Fact]
    public async Task CoursePdfEndpoint_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/courses/1/pdf");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithValidToken_Returns200()
    {
        _factory.AppRoles.Setup(r => r.GetAllAsync()).ReturnsAsync([]);

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/approles");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ValidToken());

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithTokenSignedByWrongKey_Returns401()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/approles");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ValidToken(WrongSecret));

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithMalformedToken_Returns401()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/approles");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-real-jwt");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AdminOnlyEndpoint_WithNonAdminToken_Returns403()
    {
        // AppUser management is [Authorize(Roles="Admin")]; an authenticated non-Admin is forbidden.
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/appusers");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", NonAdminToken());

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminOnlyEndpoint_WithAdminToken_Returns200()
    {
        _factory.AppUsers.Setup(r => r.GetAllAsync()).ReturnsAsync([]);

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/appusers");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ValidToken());

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AuthLogin_IsAnonymous_NoTokenRequired()
    {
        _factory.Auth.Setup(r => r.GetCredentialAsync("helen")).ReturnsAsync(new AppUserCredential
        {
            UserId = "helen",
            UserName = "Helen Chen",
            IsActive = true,
            PasswordHash = PasswordHasher.Hash("pa55word")
        });
        _factory.Auth.Setup(r => r.GetRoleIdsAsync("helen")).ReturnsAsync(["Admin"]);

        // No Authorization header at all — the request must still reach the controller.
        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { UserId = "helen", Password = "pa55word" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
