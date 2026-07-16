using CMS.API.Data;
using CMS.API.Models;
using Dapper;

namespace CMS.API.Repositories;

public class PublishStatusRepository : IPublishStatusRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public PublishStatusRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    private const string SelectList = """
        SELECT  pkid            AS Pkid,
                Description     AS Description,
                IsDraft         AS IsDraft,
                IsPublished     AS IsPublished,
                IsDiscontinued  AS IsDiscontinued
        FROM    dbo.PublishStatus
        """;

    public async Task<IEnumerable<PublishStatus>> GetAllAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<PublishStatus>($"{SelectList} ORDER BY pkid ASC");
    }

    public async Task<IEnumerable<PublishStatus>> QueryAsync(PublishStatusQuery query)
    {
        var where = new List<string>();
        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            where.Add("Description LIKE @Keyword");
            parameters.Add("Keyword", $"%{query.Keyword.Trim()}%");
        }

        if (query.IsDraft.HasValue)
        {
            where.Add("IsDraft = @IsDraft");
            parameters.Add("IsDraft", query.IsDraft.Value);
        }

        if (query.IsPublished.HasValue)
        {
            where.Add("IsPublished = @IsPublished");
            parameters.Add("IsPublished", query.IsPublished.Value);
        }

        if (query.IsDiscontinued.HasValue)
        {
            where.Add("IsDiscontinued = @IsDiscontinued");
            parameters.Add("IsDiscontinued", query.IsDiscontinued.Value);
        }

        var sql = SelectList
            + (where.Count > 0 ? $" WHERE {string.Join(" AND ", where)}" : string.Empty)
            + " ORDER BY pkid ASC";

        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<PublishStatus>(sql, parameters);
    }

    public async Task<PublishStatus?> GetByIdAsync(byte pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<PublishStatus>(
            $"{SelectList} WHERE pkid = @Pkid",
            new { Pkid = pkid });
    }

    public async Task<bool> ExistsAsync(byte pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        var count = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM dbo.PublishStatus WHERE pkid = @Pkid",
            new { Pkid = pkid });
        return count > 0;
    }

    public async Task<PublishStatus> CreateAsync(PublishStatusRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();

        await conn.ExecuteAsync("""
            INSERT INTO dbo.PublishStatus (pkid, Description, IsDraft, IsPublished, IsDiscontinued)
            VALUES (@Pkid, @Description, @IsDraft, @IsPublished, @IsDiscontinued)
            """,
            new { request.Pkid, request.Description, request.IsDraft, request.IsPublished, request.IsDiscontinued });

        return (await GetByIdAsync(request.Pkid))!;
    }

    public async Task<PublishStatus?> UpdateAsync(PublishStatusRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();

        // pkid is the PK and is immutable — only the payload columns are updated.
        var affected = await conn.ExecuteAsync("""
            UPDATE dbo.PublishStatus
            SET    Description    = @Description,
                   IsDraft        = @IsDraft,
                   IsPublished    = @IsPublished,
                   IsDiscontinued = @IsDiscontinued
            WHERE  pkid = @Pkid
            """,
            new { request.Pkid, request.Description, request.IsDraft, request.IsPublished, request.IsDiscontinued });

        return affected == 0 ? null : await GetByIdAsync(request.Pkid);
    }

    public async Task<bool> DeleteAsync(byte pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        var affected = await conn.ExecuteAsync(
            "DELETE FROM dbo.PublishStatus WHERE pkid = @Pkid",
            new { Pkid = pkid });
        return affected > 0;
    }

    /// <summary>Course and Promotion2 both carry a real FK constraint against PublishStatus.pkid.</summary>
    public async Task<int> GetDependentCountAsync(byte pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>("""
            SELECT
                (SELECT COUNT(1) FROM dbo.Course     WHERE PublishStatus_pkid = @Pkid) +
                (SELECT COUNT(1) FROM dbo.Promotion2 WHERE PublishStatus_pkid = @Pkid)
            """,
            new { Pkid = pkid });
    }
}
