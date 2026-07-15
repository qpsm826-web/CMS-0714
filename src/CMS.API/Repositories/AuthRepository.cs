using System.Text.Json;
using CMS.API.Data;
using CMS.API.Models;
using Dapper;

namespace CMS.API.Repositories;

public class AuthRepository : IAuthRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public AuthRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<AppUserCredential?> GetCredentialAsync(string userId)
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<AppUserCredential>("""
            SELECT  UserId       AS UserId,
                    UserName     AS UserName,
                    IsActive     AS IsActive,
                    PasswordHash AS PasswordHash
            FROM    dbo.AppUser
            WHERE   UserId = @UserId
            """,
            new { UserId = userId });
    }

    public async Task<IReadOnlyList<string>> GetRoleIdsAsync(string userId)
    {
        using var conn = _connectionFactory.CreateConnection();
        var roleIds = await conn.QueryAsync<string>("""
            SELECT  RoleId
            FROM    dbo.AppUserRole
            WHERE   UserId = @UserId
            ORDER BY RoleId
            """,
            new { UserId = userId });
        return roleIds.ToList();
    }

    public async Task<string> GetSigningSecretAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        var json = await conn.ExecuteScalarAsync<string?>(
            "SELECT configValue FROM dbo.SysConfig WHERE configKey = 'appConfig'");

        return ExtractSigningSecret(json);
    }

    public async Task UpdateUserNameAsync(string userId, string userName)
    {
        using var conn = _connectionFactory.CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE dbo.AppUser SET UserName = @UserName WHERE UserId = @UserId",
            new { UserId = userId, UserName = userName });
    }

    public async Task UpdatePasswordAsync(string userId, string passwordHash)
    {
        using var conn = _connectionFactory.CreateConnection();
        await conn.ExecuteAsync("""
            UPDATE dbo.AppUser
            SET    PasswordHash = @PasswordHash,
                   PasswordUpdatedTime = @PasswordUpdatedTime
            WHERE  UserId = @UserId
            """,
            new { UserId = userId, PasswordHash = passwordHash, PasswordUpdatedTime = DateTime.UtcNow });
    }

    private static string ExtractSigningSecret(string? configJson)
    {
        if (!string.IsNullOrWhiteSpace(configJson))
        {
            using var doc = JsonDocument.Parse(configJson);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("symmetricSecurityKey", out var prop) &&
                prop.ValueKind == JsonValueKind.String)
            {
                var value = prop.GetString();
                if (!string.IsNullOrEmpty(value))
                {
                    return value;
                }
            }
        }

        throw new InvalidOperationException(
            "SysConfig 'appConfig' is missing a non-empty symmetricSecurityKey value.");
    }
}
