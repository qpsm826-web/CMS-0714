namespace CMS.API.Models;

/// <summary>Slim lookup projection of dbo.JobCategory, for the Course N-N multiselect.</summary>
public class JobCategoryLookup
{
    public short Pkid { get; set; }
    public string Description { get; set; } = string.Empty;
}
