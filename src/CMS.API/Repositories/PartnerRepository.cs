using System.Data;
using CMS.API.Auditing;
using CMS.API.Data;
using CMS.API.Models;
using Dapper;

namespace CMS.API.Repositories;

public class PartnerRepository : IPartnerRepository
{
    private const string AuditTable = "Partner";

    private readonly IDbConnectionFactory _connectionFactory;
    private readonly RowAuditWriter _auditWriter;

    public PartnerRepository(IDbConnectionFactory connectionFactory, RowAuditWriter auditWriter)
    {
        _connectionFactory = connectionFactory;
        _auditWriter = auditWriter;
    }

    private const string SelectList = """
        SELECT  pkid                    AS Pkid,
                Name                    AS Name,
                AppKey                  AS AppKey,
                NameOnPartnerMenu       AS NameOnPartnerMenu,
                NameOnCourseDetailPage  AS NameOnCourseDetailPage,
                DisplayOrder            AS DisplayOrder,
                ImageFilename           AS ImageFilename
        FROM    dbo.Partner
        """;

    public async Task<IEnumerable<Partner>> GetAllAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<Partner>($"{SelectList} ORDER BY DisplayOrder ASC, pkid ASC");
    }

    public async Task<IEnumerable<Partner>> QueryAsync(PartnerQuery query)
    {
        var where = new List<string>();
        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            where.Add("""
                (Name LIKE @Keyword OR AppKey LIKE @Keyword
                 OR NameOnPartnerMenu LIKE @Keyword OR NameOnCourseDetailPage LIKE @Keyword)
                """);
            parameters.Add("Keyword", $"%{query.Keyword.Trim()}%");
        }

        var sql = SelectList
            + (where.Count > 0 ? $" WHERE {string.Join(" AND ", where)}" : string.Empty)
            + " ORDER BY DisplayOrder ASC, pkid ASC";

        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<Partner>(sql, parameters);
    }

    public async Task<Partner?> GetByIdAsync(short pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        return await LoadOnAsync(conn, null, pkid);
    }

    /// <summary>Load a single row on the caller's connection/transaction (used for audit before/after).</summary>
    private static Task<Partner?> LoadOnAsync(IDbConnection conn, IDbTransaction? tx, short pkid) =>
        conn.QuerySingleOrDefaultAsync<Partner>(
            $"{SelectList} WHERE pkid = @Pkid", new { Pkid = pkid }, tx);

    public async Task<bool> ExistsAsync(short pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        var count = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM dbo.Partner WHERE pkid = @Pkid",
            new { Pkid = pkid });
        return count > 0;
    }

    public async Task<Partner> CreateAsync(PartnerRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        var newPkid = await conn.ExecuteScalarAsync<short>("""
            INSERT INTO dbo.Partner (Name, AppKey, NameOnPartnerMenu, NameOnCourseDetailPage, DisplayOrder, ImageFilename)
            VALUES (@Name, @AppKey, @NameOnPartnerMenu, @NameOnCourseDetailPage, @DisplayOrder, @ImageFilename);
            SELECT CAST(SCOPE_IDENTITY() AS smallint);
            """,
            new
            {
                request.Name,
                request.AppKey,
                request.NameOnPartnerMenu,
                request.NameOnCourseDetailPage,
                request.DisplayOrder,
                request.ImageFilename
            },
            tx);

        var created = (await LoadOnAsync(conn, tx, newPkid))!;
        await _auditWriter.LogInsertAsync(AuditTable, created, conn, tx);
        tx.Commit();
        return created;
    }

    public async Task<Partner?> UpdateAsync(PartnerRequest request)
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
            UPDATE dbo.Partner
            SET    Name                   = @Name,
                   AppKey                 = @AppKey,
                   NameOnPartnerMenu      = @NameOnPartnerMenu,
                   NameOnCourseDetailPage = @NameOnCourseDetailPage,
                   DisplayOrder           = @DisplayOrder,
                   ImageFilename          = @ImageFilename
            WHERE  pkid = @Pkid
            """,
            new
            {
                request.Pkid,
                request.Name,
                request.AppKey,
                request.NameOnPartnerMenu,
                request.NameOnCourseDetailPage,
                request.DisplayOrder,
                request.ImageFilename
            },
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

        await conn.ExecuteAsync("DELETE FROM dbo.Partner WHERE pkid = @Pkid", new { Pkid = pkid }, tx);
        await _auditWriter.LogDeleteAsync(AuditTable, row, conn, tx);
        tx.Commit();
        return true;
    }

    /// <summary>Certification, Course, PartnerCourseGroup and Promotion2 all carry a real FK
    /// constraint against Partner.pkid; Promotion2's reference is its <c>RelatedPartner_pkid</c>
    /// column (FK_Promotion2_Partner). All are counted so a delete never orphans a dependent.</summary>
    public async Task<int> GetDependentCountAsync(short pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>("""
            SELECT
                (SELECT COUNT(1) FROM dbo.Certification     WHERE Partner_pkid = @Pkid) +
                (SELECT COUNT(1) FROM dbo.Course             WHERE Partner_pkid = @Pkid) +
                (SELECT COUNT(1) FROM dbo.PartnerCourseGroup WHERE Partner_pkid = @Pkid) +
                (SELECT COUNT(1) FROM dbo.Promotion2         WHERE RelatedPartner_pkid = @Pkid)
            """,
            new { Pkid = pkid });
    }
}
