using CMS.API.Data;
using CMS.API.Models;
using Dapper;

namespace CMS.API.Repositories;

public class PartnerRepository : IPartnerRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public PartnerRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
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
        return await conn.QuerySingleOrDefaultAsync<Partner>(
            $"{SelectList} WHERE pkid = @Pkid",
            new { Pkid = pkid });
    }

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
            });

        return (await GetByIdAsync(newPkid))!;
    }

    public async Task<Partner?> UpdateAsync(PartnerRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();

        // pkid is IDENTITY and immutable — only the payload columns are updated.
        var affected = await conn.ExecuteAsync("""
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
            });

        return affected == 0 ? null : await GetByIdAsync(request.Pkid);
    }

    public async Task<bool> DeleteAsync(short pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        var affected = await conn.ExecuteAsync(
            "DELETE FROM dbo.Partner WHERE pkid = @Pkid",
            new { Pkid = pkid });
        return affected > 0;
    }

    /// <summary>Certification, Course and PartnerCourseGroup all carry a real FK constraint
    /// against Partner.pkid.</summary>
    public async Task<int> GetDependentCountAsync(short pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>("""
            SELECT
                (SELECT COUNT(1) FROM dbo.Certification     WHERE Partner_pkid = @Pkid) +
                (SELECT COUNT(1) FROM dbo.Course             WHERE Partner_pkid = @Pkid) +
                (SELECT COUNT(1) FROM dbo.PartnerCourseGroup WHERE Partner_pkid = @Pkid)
            """,
            new { Pkid = pkid });
    }
}
