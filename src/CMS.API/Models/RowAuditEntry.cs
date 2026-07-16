namespace CMS.API.Models;

/// <summary>
/// One entry in a record's Row Audit history — the display projection of a <c>dbo.RowAudit</c> row
/// returned by <c>GET /api/rowaudit</c>. Deliberately omits TableName / PrimaryKeyValues (the caller
/// already knows them) and the surrogate pkid.
/// </summary>
public class RowAuditEntry
{
    /// <summary>When the change happened.</summary>
    public DateTime DateTime { get; set; }

    /// <summary>The user who made the change, or "system".</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>"Insert" | "Update" | "Delete".</summary>
    public string ActionType { get; set; } = string.Empty;

    /// <summary>First string column (insert/delete) or the changed-column list (update).</summary>
    public string? ActionDesc { get; set; }
}
