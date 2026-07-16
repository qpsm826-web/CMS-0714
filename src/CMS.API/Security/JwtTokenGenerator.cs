using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace CMS.API.Security;

/// <summary>Builds the signed JWT access token returned by a successful login.</summary>
public static class JwtTokenGenerator
{
    /// <summary>How long an issued token stays valid.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    /// <summary>
    /// Sign a token for the user. Carries the UserId (both <c>sub</c> and a <c>userId</c> claim)
    /// and UserName, plus one role claim per RoleId. HMAC-SHA256 with the supplied secret.
    /// </summary>
    public static string Generate(string secret, string userId, string userName, IEnumerable<string> roleIds)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId),
            new("userId", userId),
            new("userName", userName)
        };
        claims.AddRange(roleIds.Select(roleId => new Claim(ClaimTypes.Role, roleId)));

        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            claims: claims,
            notBefore: now,
            expires: now.Add(Lifetime),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
