using CMS.API.Data;
using CMS.API.Models;
using Dapper;

namespace CMS.API.Repositories;

public class CourseGroupRepository : ICourseGroupRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public CourseGroupRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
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
        return await conn.QuerySingleOrDefaultAsync<CourseGroup>(
            $"{SelectList} WHERE pkid = @Pkid",
            new { Pkid = pkid });
    }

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

        var newPkid = await conn.ExecuteScalarAsync<short>("""
            INSERT INTO dbo.CourseGroup (Description)
            VALUES (@Description);
            SELECT CAST(SCOPE_IDENTITY() AS smallint);
            """,
            new { request.Description });

        return (await GetByIdAsync(newPkid))!;
    }

    public async Task<CourseGroup?> UpdateAsync(CourseGroupRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();

        // pkid is IDENTITY and immutable — only the payload columns are updated.
        var affected = await conn.ExecuteAsync("""
            UPDATE dbo.CourseGroup
            SET    Description = @Description
            WHERE  pkid = @Pkid
            """,
            new { request.Pkid, request.Description });

        return affected == 0 ? null : await GetByIdAsync(request.Pkid);
    }

    public async Task<bool> DeleteAsync(short pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        var affected = await conn.ExecuteAsync(
            "DELETE FROM dbo.CourseGroup WHERE pkid = @Pkid",
            new { Pkid = pkid });
        return affected > 0;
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
