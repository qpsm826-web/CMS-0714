using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CMS.API.Data;
using CMS.API.Models;
using Dapper;

namespace CMS.API.Repositories;

public class AppUserRepository : IAppUserRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public AppUserRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    // PasswordHash is deliberately excluded from every projection — it never leaves the backend.
    private const string SelectList = """
        SELECT  u.pkid                AS Pkid,
                u.UserId              AS UserId,
                u.UserName            AS UserName,
                u.IsActive            AS IsActive,
                u.PasswordUpdatedTime AS PasswordUpdatedTime,
                (SELECT COUNT(1) FROM dbo.AppUserRole ur WHERE ur.UserId = u.UserId) AS RoleCount
        FROM    dbo.AppUser u
        """;

    private const string SelectRolesOfUser = """
        SELECT  r.RoleId          AS RoleId,
                r.RoleName        AS RoleName,
                r.PermissionLevel AS PermissionLevel
        FROM    dbo.AppUserRole ur
        JOIN    dbo.AppRole r ON r.RoleId = ur.RoleId
        WHERE   ur.UserId = @UserId
        ORDER BY r.PermissionLevel, r.RoleId
        """;

    public async Task<IEnumerable<AppUser>> GetAllAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<AppUser>($"{SelectList} ORDER BY u.UserId");
    }

    public async Task<IEnumerable<AppUser>> QueryAsync(AppUserQuery query)
    {
        var where = new List<string>();
        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            where.Add("(u.UserId LIKE @Keyword OR u.UserName LIKE @Keyword)");
            parameters.Add("Keyword", $"%{query.Keyword.Trim()}%");
        }

        if (query.IsActive.HasValue)
        {
            where.Add("u.IsActive = @IsActive");
            parameters.Add("IsActive", query.IsActive.Value);
        }

        var sql = SelectList
            + (where.Count > 0 ? $" WHERE {string.Join(" AND ", where)}" : string.Empty)
            + " ORDER BY u.UserId";

        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<AppUser>(sql, parameters);
    }

    public async Task<AppUser?> GetByIdAsync(string userId)
    {
        using var conn = _connectionFactory.CreateConnection();

        var user = await conn.QuerySingleOrDefaultAsync<AppUser>(
            $"{SelectList} WHERE u.UserId = @UserId",
            new { UserId = userId });

        if (user is null)
        {
            return null;
        }

        var roles = await conn.QueryAsync<AppRoleLookup>(SelectRolesOfUser, new { UserId = userId });
        user.Roles = roles.ToList();
        return user;
    }

    public async Task<bool> ExistsAsync(string userId)
    {
        using var conn = _connectionFactory.CreateConnection();
        var count = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM dbo.AppUser WHERE UserId = @UserId",
            new { UserId = userId });
        return count > 0;
    }

    public async Task<AppUser> CreateAsync(AppUserRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        // New accounts start with the system default password (SHA-256 hashed).
        var passwordHash = await GetDefaultPasswordHashAsync(conn, tx);

        await conn.ExecuteAsync("""
            INSERT INTO dbo.AppUser (UserId, UserName, IsActive, PasswordHash, PasswordUpdatedTime)
            VALUES (@UserId, @UserName, @IsActive, @PasswordHash, @PasswordUpdatedTime)
            """,
            new
            {
                request.UserId,
                request.UserName,
                request.IsActive,
                PasswordHash = passwordHash,
                PasswordUpdatedTime = DateTime.UtcNow
            },
            tx);

        await ReplaceRolesAsync(conn, tx, request.UserId, request.Roles);
        tx.Commit();

        return (await GetByIdAsync(request.UserId))!;
    }

    public async Task<AppUser?> UpdateAsync(AppUserRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        // UserId is the immutable PK; PasswordHash / PasswordUpdatedTime are never touched here.
        var affected = await conn.ExecuteAsync("""
            UPDATE dbo.AppUser
            SET    UserName = @UserName,
                   IsActive = @IsActive
            WHERE  UserId = @UserId
            """,
            new { request.UserId, request.UserName, request.IsActive },
            tx);

        if (affected == 0)
        {
            tx.Rollback();
            return null;
        }

        await ReplaceRolesAsync(conn, tx, request.UserId, request.Roles);
        tx.Commit();

        return await GetByIdAsync(request.UserId);
    }

    public async Task<bool> DeleteAsync(string userId)
    {
        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        // The user's own AppUserRole rows are removed alongside it (not treated as dependents).
        await conn.ExecuteAsync(
            "DELETE FROM dbo.AppUserRole WHERE UserId = @UserId",
            new { UserId = userId },
            tx);

        var affected = await conn.ExecuteAsync(
            "DELETE FROM dbo.AppUser WHERE UserId = @UserId",
            new { UserId = userId },
            tx);

        tx.Commit();
        return affected > 0;
    }

    public async Task<bool> ResetPasswordAsync(string userId)
    {
        using var conn = _connectionFactory.CreateConnection();

        var passwordHash = await GetDefaultPasswordHashAsync(conn, null);

        var affected = await conn.ExecuteAsync("""
            UPDATE dbo.AppUser
            SET    PasswordHash = @PasswordHash,
                   PasswordUpdatedTime = @PasswordUpdatedTime
            WHERE  UserId = @UserId
            """,
            new { UserId = userId, PasswordHash = passwordHash, PasswordUpdatedTime = DateTime.UtcNow });

        return affected > 0;
    }

    /// <summary>n-n write pattern: delete-then-reinsert the AppUserRole rows for this user.</summary>
    private static async Task ReplaceRolesAsync(
        IDbConnection conn,
        IDbTransaction tx,
        string userId,
        IEnumerable<string> roleIds)
    {
        await conn.ExecuteAsync(
            "DELETE FROM dbo.AppUserRole WHERE UserId = @UserId",
            new { UserId = userId },
            tx);

        var rows = roleIds
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct()
            .Select(r => new { UserId = userId, RoleId = r })
            .ToList();

        if (rows.Count > 0)
        {
            await conn.ExecuteAsync(
                "INSERT INTO dbo.AppUserRole (UserId, RoleId) VALUES (@UserId, @RoleId)",
                rows,
                tx);
        }
    }

    /// <summary>Reads SysConfig.appConfig JSON, extracts defaultPassword, and SHA-256 hashes it.</summary>
    private static async Task<string> GetDefaultPasswordHashAsync(IDbConnection conn, IDbTransaction? tx)
    {
        var json = await conn.ExecuteScalarAsync<string?>(
            "SELECT configValue FROM dbo.SysConfig WHERE configKey = 'appConfig'",
            transaction: tx);

        return HashPassword(ExtractDefaultPassword(json));
    }

    private static string ExtractDefaultPassword(string? configJson)
    {
        if (!string.IsNullOrWhiteSpace(configJson))
        {
            using var doc = JsonDocument.Parse(configJson);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("defaultPassword", out var prop) &&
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
            "SysConfig 'appConfig' is missing a non-empty defaultPassword value.");
    }

    private static string HashPassword(string password)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
