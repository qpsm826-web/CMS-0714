using CMS.API.Data;
using CMS.API.Models;
using Dapper;

namespace CMS.API.Repositories;

public class AppRoleRepository : IAppRoleRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public AppRoleRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    private const string SelectList = """
        SELECT  r.pkid            AS Pkid,
                r.RoleId          AS RoleId,
                r.RoleName        AS RoleName,
                r.PermissionLevel AS PermissionLevel,
                r.Description     AS Description,
                (SELECT COUNT(1) FROM dbo.AppUserRole ur WHERE ur.RoleId = r.RoleId) AS UserCount
        FROM    dbo.AppRole r
        """;

    private const string SelectUsersOfRole = """
        SELECT  u.UserId   AS UserId,
                u.UserName AS UserName,
                u.IsActive AS IsActive
        FROM    dbo.AppUserRole ur
        JOIN    dbo.AppUser u ON u.UserId = ur.UserId
        WHERE   ur.RoleId = @RoleId
        ORDER BY u.UserName
        """;

    public async Task<IEnumerable<AppRole>> GetAllAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<AppRole>($"{SelectList} ORDER BY r.PermissionLevel, r.RoleId");
    }

    public async Task<IEnumerable<AppRole>> QueryAsync(AppRoleQuery query)
    {
        var where = new List<string>();
        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            where.Add("(r.RoleId LIKE @Keyword OR r.RoleName LIKE @Keyword OR r.Description LIKE @Keyword)");
            parameters.Add("Keyword", $"%{query.Keyword.Trim()}%");
        }

        if (query.PermissionLevelFrom.HasValue)
        {
            where.Add("r.PermissionLevel >= @PermissionLevelFrom");
            parameters.Add("PermissionLevelFrom", query.PermissionLevelFrom.Value);
        }

        if (query.PermissionLevelTo.HasValue)
        {
            where.Add("r.PermissionLevel <= @PermissionLevelTo");
            parameters.Add("PermissionLevelTo", query.PermissionLevelTo.Value);
        }

        var sql = SelectList
            + (where.Count > 0 ? $" WHERE {string.Join(" AND ", where)}" : string.Empty)
            + " ORDER BY r.PermissionLevel, r.RoleId";

        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<AppRole>(sql, parameters);
    }

    public async Task<AppRole?> GetByIdAsync(string roleId)
    {
        using var conn = _connectionFactory.CreateConnection();

        var role = await conn.QuerySingleOrDefaultAsync<AppRole>(
            $"{SelectList} WHERE r.RoleId = @RoleId",
            new { RoleId = roleId });

        if (role is null)
        {
            return null;
        }

        var users = await conn.QueryAsync<AppUserLookup>(SelectUsersOfRole, new { RoleId = roleId });
        role.Users = users.ToList();
        return role;
    }

    public async Task<bool> ExistsAsync(string roleId)
    {
        using var conn = _connectionFactory.CreateConnection();
        var count = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM dbo.AppRole WHERE RoleId = @RoleId",
            new { RoleId = roleId });
        return count > 0;
    }

    public async Task<int> GetUserCountAsync(string roleId)
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM dbo.AppUserRole WHERE RoleId = @RoleId",
            new { RoleId = roleId });
    }

    public async Task<AppRole> CreateAsync(AppRoleRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        await conn.ExecuteAsync("""
            INSERT INTO dbo.AppRole (RoleId, RoleName, PermissionLevel, Description)
            VALUES (@RoleId, @RoleName, @PermissionLevel, @Description)
            """,
            new { request.RoleId, request.RoleName, request.PermissionLevel, request.Description },
            tx);

        await ReplaceUsersAsync(conn, tx, request.RoleId, request.Users);
        tx.Commit();

        return (await GetByIdAsync(request.RoleId))!;
    }

    public async Task<AppRole?> UpdateAsync(AppRoleRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        // RoleId is the PK and is immutable — only the payload columns are updated.
        var affected = await conn.ExecuteAsync("""
            UPDATE dbo.AppRole
            SET    RoleName        = @RoleName,
                   PermissionLevel = @PermissionLevel,
                   Description     = @Description
            WHERE  RoleId = @RoleId
            """,
            new { request.RoleId, request.RoleName, request.PermissionLevel, request.Description },
            tx);

        if (affected == 0)
        {
            tx.Rollback();
            return null;
        }

        await ReplaceUsersAsync(conn, tx, request.RoleId, request.Users);
        tx.Commit();

        return await GetByIdAsync(request.RoleId);
    }

    public async Task<bool> DeleteAsync(string roleId)
    {
        using var conn = _connectionFactory.CreateConnection();
        var affected = await conn.ExecuteAsync(
            "DELETE FROM dbo.AppRole WHERE RoleId = @RoleId",
            new { RoleId = roleId });
        return affected > 0;
    }

    /// <summary>n-n write pattern: delete-then-reinsert the AppUserRole rows for this role.</summary>
    private static async Task ReplaceUsersAsync(
        System.Data.IDbConnection conn,
        System.Data.IDbTransaction tx,
        string roleId,
        IEnumerable<string> userIds)
    {
        await conn.ExecuteAsync(
            "DELETE FROM dbo.AppUserRole WHERE RoleId = @RoleId",
            new { RoleId = roleId },
            tx);

        var rows = userIds
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Distinct()
            .Select(u => new { UserId = u, RoleId = roleId })
            .ToList();

        if (rows.Count > 0)
        {
            await conn.ExecuteAsync(
                "INSERT INTO dbo.AppUserRole (UserId, RoleId) VALUES (@UserId, @RoleId)",
                rows,
                tx);
        }
    }
}
