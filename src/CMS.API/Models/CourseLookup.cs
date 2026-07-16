namespace CMS.API.Models;

/// <summary>Slim lookup projection of dbo.Course, for future FK dropdowns.</summary>
public class CourseLookup
{
    public int Pkid { get; set; }
    public string CourseId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
}
