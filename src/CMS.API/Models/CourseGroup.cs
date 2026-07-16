namespace CMS.API.Models;

/// <summary>Response model for dbo.CourseGroup (PK = pkid, smallint IDENTITY).</summary>
public class CourseGroup
{
    public short Pkid { get; set; }
    public string Description { get; set; } = string.Empty;
}
