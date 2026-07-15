namespace CMS.API.Models;

/// <summary>Slim lookup projection of dbo.PublishStatus, for FK dropdowns.</summary>
public class PublishStatusLookup
{
    public byte Pkid { get; set; }
    public string Description { get; set; } = string.Empty;
}
