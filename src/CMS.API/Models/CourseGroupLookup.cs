namespace CMS.API.Models;

/// <summary>Slim lookup projection of dbo.CourseGroup, for FK dropdowns.</summary>
public class CourseGroupLookup
{
    public short Pkid { get; set; }
    public string Description { get; set; } = string.Empty;
}
