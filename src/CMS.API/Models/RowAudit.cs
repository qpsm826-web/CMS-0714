namespace CMS.API.Models;

/// <summary>
/// One row written to dbo.RowAudit describing a single Insert / Update / Delete on a business
/// table. <c>Pkid</c> is IDENTITY and never supplied on insert.
/// </summary>
public class RowAudit
{
    public int Pkid { get; set; }

    /// <summary>The business table the change was made to (e.g. "Course").</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Signed-in user's UserName, or "system" when there is no authenticated user.</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>The affected row's pkid, as a string.</summary>
    public string PrimaryKeyValues { get; set; } = string.Empty;

    /// <summary>"Insert" | "Update" | "Delete".</summary>
    public string ActionType { get; set; } = string.Empty;

    /// <summary>
    /// Insert/Delete: the entity's first string property value. Update: comma-separated names of
    /// the changed properties. Capped at 1000 characters.
    /// </summary>
    public string? ActionDesc { get; set; }

    /// <summary>When the change happened.</summary>
    public DateTime DateTime { get; set; }
}
