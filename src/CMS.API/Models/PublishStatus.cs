namespace CMS.API.Models;

/// <summary>Response model for dbo.PublishStatus (PK = pkid, tinyint, NOT IDENTITY).</summary>
public class PublishStatus
{
    public byte Pkid { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsDraft { get; set; }
    public bool IsPublished { get; set; }
    public bool IsDiscontinued { get; set; }
}
