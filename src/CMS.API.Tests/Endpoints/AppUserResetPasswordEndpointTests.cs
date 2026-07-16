using System.Net;
using System.Net.Http.Headers;
using CMS.API.Security;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>
/// End-to-end tests of POST /api/appusers/{id}/reset-password with the real auth pipeline: the
/// action is Admin-only, so a non-Admin caller is refused (403) and only an Admin token drives the
/// reset. No password or hash crosses the wire — the request carries only the target UserId and the
/// success response has no body.
/// </summary>
public class AppUserResetPasswordEndpointTests : IClassFixture<SecuredApiFactory>
{
    // 32-byte secret — long enough for HMAC-SHA256 signing/validation.
    private const string Secret = "test-signing-secret-0123456789abcdef";

    private readonly SecuredApiFactory _factory;
    private readonly HttpClient _client;

    public AppUserResetPasswordEndpointTests(SecuredApiFactory factory)
    {
        _factory = factory;
        _factory.Auth.Reset();
        _factory.AppUsers.Reset();
        // The signing key is resolved from the (mocked) repository during token validation.
        _factory.Auth.Setup(r => r.GetSigningSecretAsync()).ReturnsAsync(Secret);
        _client = factory.CreateClient();
    }

    private static string TokenWithRoles(params string[] roleIds) =>
        JwtTokenGenerator.Generate(Secret, "boss", "The Boss", roleIds);

    private HttpRequestMessage Reset(string userId, string? token)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Post, $"/api/appusers/{userId}/reset-password");
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        return request;
    }

    [Fact]
    public async Task ResetPassword_AsAdmin_Returns204_AndResetsTargetUser()
    {
        _factory.AppUsers.Setup(r => r.ResetPasswordAsync("helen")).ReturnsAsync(true);

        var response = await _client.SendAsync(Reset("helen", TokenWithRoles("Admin")));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        // The reset (SHA-256(defaultPassword) from SysConfig + PasswordUpdatedTime = now) is the
        // documented job of ResetPasswordAsync; here we prove the endpoint delegates to it once.
        _factory.AppUsers.Verify(r => r.ResetPasswordAsync("helen"), Times.Once);
    }

    [Fact]
    public async Task ResetPassword_AsAdmin_ReturnsNoPasswordOrHash()
    {
        _factory.AppUsers.Setup(r => r.ResetPasswordAsync("helen")).ReturnsAsync(true);

        var response = await _client.SendAsync(Reset("helen", TokenWithRoles("Admin")));

        var raw = await response.Content.ReadAsStringAsync();
        Assert.Equal(string.Empty, raw);
        Assert.DoesNotContain("password", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hash", raw, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResetPassword_AsAdmin_MissingUser_Returns404()
    {
        _factory.AppUsers.Setup(r => r.ResetPasswordAsync("ghost")).ReturnsAsync(false);

        var response = await _client.SendAsync(Reset("ghost", TokenWithRoles("Admin")));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_AsNonAdmin_Returns403_AndResetsNothing()
    {
        var response = await _client.SendAsync(Reset("helen", TokenWithRoles("User", "Editor")));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        _factory.AppUsers.Verify(r => r.ResetPasswordAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ResetPassword_WithoutToken_Returns401_AndResetsNothing()
    {
        var response = await _client.SendAsync(Reset("helen", token: null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        _factory.AppUsers.Verify(r => r.ResetPasswordAsync(It.IsAny<string>()), Times.Never);
    }
}
