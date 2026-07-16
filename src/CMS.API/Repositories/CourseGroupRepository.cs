using System.Data;
using CMS.API.Auditing;
using CMS.API.Data;
using CMS.API.Models;
using Dapper;

namespace CMS.API.Repositories;

public class CourseGroupRepository : ICourseGroupRepository
{
    private const string AuditTable = "CourseGroup";

    private readonly IDbConnectionFactory _connectionFactory;
    private readonly RowAuditWriter _auditWriter;

    public CourseGroupRepository(IDbConnectionFactory connectionFactory, RowAuditWriter auditWriter)
    {
        _connectionFactory = connectionFactory;
        _auditWriter = auditWriter;
    }

    private const string SelectList = """
        SELECT  pkid        AS Pkid,
                Description AS Description
        FROM    dbo.CourseGroup
        """;

    public async Task<IEnumerable<CourseGroup>> GetAllAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<CourseGroup>($"{SelectList} ORDER BY pkid ASC");
    }

    public async Task<IEnumerable<CourseGroup>> QueryAsync(CourseGroupQuery query)
    {
        var where = new List<string>();
        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            where.Add("Description LIKE @Keyword");
            parameters.Add("Keyword", $"%{query.Keyword.Trim()}%");
        }

        var sql = SelectList
            + (where.Count > 0 ? $" WHERE {string.Join(" AND ", where)}" : string.Empty)
            + " ORDER BY pkid ASC";

        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<CourseGroup>(sql, parameters);
    }

    public async Task<CourseGroup?> GetByIdAsync(short pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        return await LoadOnAsync(conn, null, pkid);
    }

    /// <summary>Load a single row on the caller's connection/transaction (used for audit before/after).</summary>
    private static Task<CourseGroup?> LoadOnAsync(IDbConnection conn, IDbTransaction? tx, short pkid) =>
        conn.QuerySingleOrDefaultAsync<CourseGroup>(
            $"{SelectList} WHERE pkid = @Pkid", new { Pkid = pkid }, tx);

    public async Task<bool> ExistsAsync(short pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        var count = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM dbo.CourseGroup WHERE pkid = @Pkid",
            new { Pkid = pkid });
        return count > 0;
    }

    public async Task<CourseGroup> CreateAsync(CourseGroupRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        var newPkid = await conn.ExecuteScalarAsync<short>("""
            INSERT INTO dbo.CourseGroup (Description)
            VALUES (@Description);
            SELECT CAST(SCOPE_IDENTITY() AS smallint);
            """,
            new { request.Description },
            tx);

        var created = (await LoadOnAsync(conn, tx, newPkid))!;
        await _auditWriter.LogInsertAsync(AuditTable, created, conn, tx);
        tx.Commit();
        return created;
    }

    public async Task<CourseGroup?> UpdateAsync(CourseGroupRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        var before = await LoadOnAsync(conn, tx, request.Pkid);
        if (before is null)
        {
            tx.Rollback();
            return null;
        }

        // pkid is IDENTITY and immutable — only the payload columns are updated.
        await conn.ExecuteAsync("""
            UPDATE dbo.CourseGroup
            SET    Description = @Description
            WHERE  pkid = @Pkid
            """,
            new { request.Pkid, request.Description },
            tx);

        var after = (await LoadOnAsync(conn, tx, request.Pkid))!;
        await _auditWriter.LogUpdateAsync(AuditTable, before, after, conn, tx);
        tx.Commit();
        return after;
    }

    public async Task<bool> DeleteAsync(short pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        var row = await LoadOnAsync(conn, tx, pkid);
        if (row is null)
        {
            tx.Rollback();
            return false;
        }

        await conn.ExecuteAsync("DELETE FROM dbo.CourseGroup WHERE pkid = @Pkid", new { Pkid = pkid }, tx);
        await _auditWriter.LogDeleteAsync(AuditTable, row, conn, tx);
        tx.Commit();
        return true;
    }

    /// <summary>Course and PartnerCourseGroup both carry a real FK constraint against
    /// CourseGroup.pkid.</summary>
    public async Task<int> GetDependentCountAsync(short pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>("""
            SELECT
                (SELECT COUNT(1) FROM dbo.Course             WHERE CourseGroup_pkid = @Pkid) +
                (SELECT COUNT(1) FROM dbo.PartnerCourseGroup WHERE CourseGroup_pkid = @Pkid)
            """,
            new { Pkid = pkid });
    }
}
