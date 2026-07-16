using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CMS.API.Models;
using CMS.API.Security;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>
/// End-to-end tests of POST /api/auth/change-password: the current password is verified against
/// the stored hash, the new password must satisfy the complexity policy, the confirmation must
/// match, and only then is SHA-256(new password) written. Every failure leaves the stored password
/// untouched. The UserId is taken from the JWT, never the body.
/// </summary>
public class AuthChangePasswordEndpointTests : IClassFixture<SecuredApiFactory>
{
    // 32-byte secret — long enough for HMAC-SHA256 signing/validation.
    private const string Secret = "test-signing-secret-0123456789abcdef";
    private const string CurrentPassword = "OldPa55!";

    private readonly SecuredApiFactory _factory;
    private readonly HttpClient _client;

    public AuthChangePasswordEndpointTests(SecuredApiFactory factory)
    {
        _factory = factory;
        _factory.Auth.Reset();
        // The signing key is resolved from the (mocked) repository during token validation.
        _factory.Auth.Setup(r => r.GetSigningSecretAsync()).ReturnsAsync(Secret);
        // "helen" exists with a known current password so the current-password check can pass.
        _factory.Auth.Setup(r => r.GetCredentialAsync("helen")).ReturnsAsync(new AppUserCredential
        {
            UserId = "helen",
            UserName = "Helen Chen",
            IsActive = true,
            PasswordHash = PasswordHasher.Hash(CurrentPassword)
        });
        _client = factory.CreateClient();
    }

    private static string TokenFor(string userId, string userName = "Helen Chen") =>
        JwtTokenGenerator.Generate(Secret, userId, userName, ["Admin"]);

    private HttpRequestMessage Post(string token, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/change-password")
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    [Fact]
    public async Task ChangePassword_ValidChange_UpdatesHashToSha256OfNewPassword()
    {
        const string newPassword = "NewPa55word!";

        var response = await _client.SendAsync(Post(TokenFor("helen"), new
        {
            currentPassword = CurrentPassword,
            newPassword,
            confirmPassword = newPassword
        }));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        // PasswordHash is set to SHA-256(new password); the repository also stamps PasswordUpdatedTime.
        _factory.Auth.Verify(
            r => r.UpdatePasswordAsync("helen", PasswordHasher.Hash(newPassword)), Times.Once);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_Returns400_AndChangesNothing()
    {
        var response = await _client.SendAsync(Post(TokenFor("helen"), new
        {
            currentPassword = "not-the-current-password",
            newPassword = "NewPa55word!",
            confirmPassword = "NewPa55word!"
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        _factory.Auth.Verify(
            r => r.UpdatePasswordAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ChangePassword_TooShort_Returns400WithComplexityMessage_AndChangesNothing()
    {
        var response = await _client.SendAsync(Post(TokenFor("helen"), new
        {
            currentPassword = CurrentPassword,
            newPassword = "Ab1!",   // covers 4 classes but only 4 chars long
            confirmPassword = "Ab1!"
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(PasswordPolicy.ComplexityMessage, problem!.Detail);
        _factory.Auth.Verify(
            r => r.UpdatePasswordAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ChangePassword_TooFewCharacterClasses_Returns400WithComplexityMessage_AndChangesNothing()
    {
        var response = await _client.SendAsync(Post(TokenFor("helen"), new
        {
            currentPassword = CurrentPassword,
            newPassword = "abcdefghij",   // 10 chars but only one class (lowercase)
            confirmPassword = "abcdefghij"
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(PasswordPolicy.ComplexityMessage, problem!.Detail);
        _factory.Auth.Verify(
            r => r.UpdatePasswordAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ChangePassword_ConfirmationMismatch_Returns400_AndChangesNothing()
    {
        var response = await _client.SendAsync(Post(TokenFor("helen"), new
        {
            currentPassword = CurrentPassword,
            newPassword = "NewPa55word!",
            confirmPassword = "DifferentPa55!"
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        _factory.Auth.Verify(
            r => r.UpdatePasswordAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ChangePassword_WithoutToken_Returns401_AndChangesNothing()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/change-password", new
        {
            currentPassword = CurrentPassword,
            newPassword = "NewPa55word!",
            confirmPassword = "NewPa55word!"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        _factory.Auth.Verify(
            r => r.UpdatePasswordAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ChangePassword_NeverEchoesAPasswordHash()
    {
        const string newPassword = "NewPa55word!";

        var response = await _client.SendAsync(Post(TokenFor("helen"), new
        {
            currentPassword = CurrentPassword,
            newPassword,
            confirmPassword = newPassword
        }));

        var raw = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(PasswordHasher.Hash(newPassword), raw, StringComparison.OrdinalIgnoreCase);
    }
}
