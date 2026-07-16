using System.Data;
using CMS.API.Auditing;
using CMS.API.Data;
using CMS.API.Models;
using Dapper;

namespace CMS.API.Repositories;

public class AppRoleRepository : IAppRoleRepository
{
    private const string AuditTable = "AppRole";

    private readonly IDbConnectionFactory _connectionFactory;
    private readonly RowAuditWriter _auditWriter;

    public AppRoleRepository(IDbConnectionFactory connectionFactory, RowAuditWriter auditWriter)
    {
        _connectionFactory = connectionFactory;
        _auditWriter = auditWriter;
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

    // Root columns only (no derived UserCount / Users) — the shape compared for the audit, so
    // replacing the n-n membership never shows up as a changed "column".
    private const string SelectRow = """
        SELECT  pkid AS Pkid, RoleId AS RoleId, RoleName AS RoleName,
                PermissionLevel AS PermissionLevel, Description AS Description
        FROM    dbo.AppRole
        """;

    private static Task<AppRole?> LoadRowOnAsync(IDbConnection conn, IDbTransaction? tx, string roleId) =>
        conn.QuerySingleOrDefaultAsync<AppRole>($"{SelectRow} WHERE RoleId = @RoleId", new { RoleId = roleId }, tx);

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

        var created = (await LoadRowOnAsync(conn, tx, request.RoleId))!;
        await _auditWriter.LogInsertAsync(AuditTable, created, conn, tx);
        tx.Commit();

        return (await GetByIdAsync(request.RoleId))!;
    }

    public async Task<AppRole?> UpdateAsync(AppRoleRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        // Load the pre-update row so the audit lists exactly the columns that change.
        var before = await LoadRowOnAsync(conn, tx, request.RoleId);
        if (before is null)
        {
            tx.Rollback();
            return null;
        }

        // RoleId is the PK and is immutable — only the payload columns are updated.
        await conn.ExecuteAsync("""
            UPDATE dbo.AppRole
            SET    RoleName        = @RoleName,
                   PermissionLevel = @PermissionLevel,
                   Description     = @Description
            WHERE  RoleId = @RoleId
            """,
            new { request.RoleId, request.RoleName, request.PermissionLevel, request.Description },
            tx);

        await ReplaceUsersAsync(conn, tx, request.RoleId, request.Users);

        var after = (await LoadRowOnAsync(conn, tx, request.RoleId))!;
        await _auditWriter.LogUpdateAsync(AuditTable, before, after, conn, tx);
        tx.Commit();

        return await GetByIdAsync(request.RoleId);
    }

    public async Task<bool> DeleteAsync(string roleId)
    {
        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        // Load the row first so the audit can record its first string column.
        var row = await LoadRowOnAsync(conn, tx, roleId);
        if (row is null)
        {
            tx.Rollback();
            return false;
        }

        await conn.ExecuteAsync("DELETE FROM dbo.AppRole WHERE RoleId = @RoleId", new { RoleId = roleId }, tx);
        await _auditWriter.LogDeleteAsync(AuditTable, row, conn, tx);
        tx.Commit();
        return true;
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
