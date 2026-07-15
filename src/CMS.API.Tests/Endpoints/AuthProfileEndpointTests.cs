using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CMS.API.Models;
using CMS.API.Security;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>
/// End-to-end tests of PUT /api/auth/profile: the endpoint renames the JWT's user, takes the
/// UserId from the token (never the body), and rejects an empty/whitespace UserName.
/// </summary>
public class AuthProfileEndpointTests : IClassFixture<SecuredApiFactory>
{
    // 32-byte secret — long enough for HMAC-SHA256 signing/validation.
    private const string Secret = "test-signing-secret-0123456789abcdef";

    private readonly SecuredApiFactory _factory;
    private readonly HttpClient _client;

    public AuthProfileEndpointTests(SecuredApiFactory factory)
    {
        _factory = factory;
        _factory.Auth.Reset();
        // The signing key is resolved from the (mocked) repository during token validation.
        _factory.Auth.Setup(r => r.GetSigningSecretAsync()).ReturnsAsync(Secret);
        _client = factory.CreateClient();
    }

    private static string TokenFor(string userId, string userName = "Helen Chen") =>
        JwtTokenGenerator.Generate(Secret, userId, userName, ["Admin"]);

    private HttpRequestMessage Put(string token, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, "/api/auth/profile")
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    [Fact]
    public async Task UpdateProfile_UpdatesUserNameForJwtUser()
    {
        var response = await _client.SendAsync(Put(TokenFor("helen"), new { userName = "Helen Wu" }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ProfileResponse>();
        Assert.NotNull(body);
        Assert.Equal("helen", body!.UserId);
        Assert.Equal("Helen Wu", body.UserName);
        _factory.Auth.Verify(r => r.UpdateUserNameAsync("helen", "Helen Wu"), Times.Once);
    }

    [Fact]
    public async Task UpdateProfile_IgnoresUserIdInBody_UsesTokenUserId()
    {
        // The body names a different user; the endpoint must rename the token's user only.
        var response = await _client.SendAsync(
            Put(TokenFor("helen"), new { userId = "attacker", userName = "Helen Wu" }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        _factory.Auth.Verify(r => r.UpdateUserNameAsync("helen", "Helen Wu"), Times.Once);
        _factory.Auth.Verify(r => r.UpdateUserNameAsync("attacker", It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task UpdateProfile_TrimsUserName()
    {
        var response = await _client.SendAsync(
            Put(TokenFor("helen"), new { userName = "   Helen Wu   " }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        _factory.Auth.Verify(r => r.UpdateUserNameAsync("helen", "Helen Wu"), Times.Once);
    }

    [Fact]
    public async Task UpdateProfile_WhitespaceUserName_Returns400_AndDoesNotUpdate()
    {
        var response = await _client.SendAsync(Put(TokenFor("helen"), new { userName = "   " }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        _factory.Auth.Verify(r => r.UpdateUserNameAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task UpdateProfile_EmptyUserName_Returns400_AndDoesNotUpdate()
    {
        var response = await _client.SendAsync(Put(TokenFor("helen"), new { userName = "" }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        _factory.Auth.Verify(r => r.UpdateUserNameAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task UpdateProfile_WithoutToken_Returns401()
    {
        var response = await _client.PutAsJsonAsync("/api/auth/profile", new { userName = "Helen Wu" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        _factory.Auth.Verify(r => r.UpdateUserNameAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }
}
