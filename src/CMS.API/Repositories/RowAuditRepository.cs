using CMS.API.Data;
using CMS.API.Models;
using Dapper;

namespace CMS.API.Repositories;

public class RowAuditRepository : IRowAuditRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public RowAuditRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<RowAuditEntry>> GetForRecordAsync(string tableName, string primaryKeyValues)
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<RowAuditEntry>("""
            SELECT  [DateTime] AS DateTime,
                    UserName   AS UserName,
                    ActionType AS ActionType,
                    ActionDesc AS ActionDesc
            FROM    dbo.RowAudit
            WHERE   TableName = @TableName
              AND   PrimaryKeyValues = @PrimaryKeyValues
            ORDER BY [DateTime] DESC, pkid DESC
            """,
            new { TableName = tableName, PrimaryKeyValues = primaryKeyValues });
    }
}
