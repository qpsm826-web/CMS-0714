using CMS.API.Models;

namespace CMS.API.Repositories;

public interface IRowAuditRepository
{
    /// <summary>
    /// The audit history of one record — every <c>dbo.RowAudit</c> row for the given table name and
    /// primary-key value — newest first.
    /// </summary>
    Task<IEnumerable<RowAuditEntry>> GetForRecordAsync(string tableName, string primaryKeyValues);
}
