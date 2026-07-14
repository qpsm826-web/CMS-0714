using CMS.API.Data;
using CMS.API.Models;
using Dapper;

namespace CMS.API.Repositories;

public class LookupRepository : ILookupRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public LookupRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<AppUserLookup>> GetAppUsersAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<AppUserLookup>("""
            SELECT  UserId   AS UserId,
                    UserName AS UserName,
                    IsActive AS IsActive
            FROM    dbo.AppUser
            ORDER BY UserName
            """);
    }
}
