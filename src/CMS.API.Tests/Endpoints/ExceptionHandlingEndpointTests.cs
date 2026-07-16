using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CMS.API.Middleware;
using CMS.API.Models;
using CMS.API.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>
/// End-to-end tests of the global exception handling: an unhandled exception becomes one safe,
/// generic 500 that leaks nothing, while the meaningful 401 / 403 / 400 responses are unchanged.
/// </summary>
public class ExceptionHandlingEndpointTests : IClassFixture<AppRoleApiFactory>, IClassFixture<SecuredApiFactory>
{
    // 32-byte secret — long enough for HMAC-SHA256 signing/validation.
    private const string Secret = "test-signing-secret-0123456789abcdef";

    private readonly AppRoleApiFactory _open;
    private readonly SecuredApiFactory _secured;
    private readonly HttpClient _openClient;
    private readonly HttpClient _securedClient;

    public ExceptionHandlingEndpointTests(AppRoleApiFactory open, SecuredApiFactory secured)
    {
        _open = open;
        _open.AppRoles.Reset();
        // Run outside Development so the framework's developer exception page is off and our
        // ExceptionHandlingMiddleware is the effective handler — i.e. the production path.
        _openClient = open.WithWebHostBuilder(b => b.UseEnvironment("Production")).CreateClient();

        _secured = secured;
        _secured.Auth.Reset();
        _secured.AppRoles.Reset();
        _secured.AppUsers.Reset();
        _secured.Auth.Setup(r => r.GetSigningSecretAsync()).ReturnsAsync(Secret);
        _securedClient = secured.CreateClient();
    }

    private static string Token(params string[] roles) =>
        JwtTokenGenerator.Generate(Secret, "bob", "Bob Chen", roles);

    [Fact]
    public async Task UnhandledException_Returns500_WithGenericMessage_AndNoLeakedInternals()
    {
        // The repository blows up with a message full of things that must never reach the client.
        _open.AppRoles
            .Setup(r => r.GetAllAsync())
            .ThrowsAsync(new InvalidOperationException(
                "SqlException: Timeout expired running SELECT * FROM dbo.AppUser; " +
                "Server=.\\SQLEXPRESS;User Id=sa;Password=sup3rSecret"));

        var response = await _openClient.GetAsync("/api/approles");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        // Exactly the generic, safe message — nothing else.
        var problem = JsonSerializer.Deserialize<ProblemDetails>(body, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Equal(ExceptionHandlingMiddleware.GenericErrorMessage, problem!.Detail);
        Assert.Equal(500, problem.Status);

        // No exception text, SQL, connection details, or stack trace leaked.
        Assert.DoesNotContain("SqlException", body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain("SELECT", body);
        Assert.DoesNotContain("dbo.AppUser", body);
        Assert.DoesNotContain("SQLEXPRESS", body);
        Assert.DoesNotContain("Password", body);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("   at ", body); // a stack-frame line marker
    }

    [Fact]
    public async Task ValidationError_IsUnchanged_Returns400_NotHandledAsA500()
    {
        // Missing required fields — [ApiController] model validation, not an exception.
        var response = await _openClient.PostAsJsonAsync("/api/approles", new { });
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain(ExceptionHandlingMiddleware.GenericErrorMessage, body);
    }

    [Fact]
    public async Task Unauthenticated_IsUnchanged_Returns401()
    {
        // No Authorization header — the global fallback policy rejects before any controller runs.
        var response = await _securedClient.GetAsync("/api/approles");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Forbidden_IsUnchanged_Returns403()
    {
        // A valid token that lacks the Admin role hitting an Admin-only endpoint → 403, not 500.
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/appusers/bob/reset-password");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token("Viewer"));

        var response = await _securedClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
