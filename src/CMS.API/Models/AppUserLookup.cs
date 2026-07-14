namespace CMS.API.Models;

/// <summary>Slim lookup projection of dbo.AppUser, used for the role's user multiselect.</summary>
public class AppUserLookup
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    /// <summary>Display label, e.g. "Miles Sun (miles@uuu.com.tw)".</summary>
    public string Label => $"{UserName} ({UserId})";
}
