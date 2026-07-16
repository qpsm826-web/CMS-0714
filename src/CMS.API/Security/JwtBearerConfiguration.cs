using System.Security.Claims;
using System.Text;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CMS.API.Security;

/// <summary>
/// Configures JWT bearer validation to trust exactly the tokens the AuthController issues:
/// the signing key is <c>SysConfig.appConfig.symmetricSecurityKey</c>, resolved from the DB
/// (via <see cref="IAuthRepository"/>) at validation time so it always matches the live key —
/// never hard-coded, and honoured even when the repository is a test double.
/// </summary>
public sealed class JwtBearerConfiguration : IConfigureNamedOptions<JwtBearerOptions>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public JwtBearerConfiguration(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public void Configure(string? name, JwtBearerOptions options) => Configure(options);

    public void Configure(JwtBearerOptions options)
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            // The token is a bearer of identity, not issued/consumed by named parties.
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeyResolver = ResolveSigningKeys,
            // Tokens carry roles as ClaimTypes.Role (see JwtTokenGenerator).
            RoleClaimType = ClaimTypes.Role
        };
    }

    private IEnumerable<SecurityKey> ResolveSigningKeys(
        string token, SecurityToken securityToken, string? kid, TokenValidationParameters parameters)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAuthRepository>();
        var secret = repository.GetSigningSecretAsync().GetAwaiter().GetResult();
        return [new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret))];
    }
}
