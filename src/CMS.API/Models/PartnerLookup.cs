namespace CMS.API.Models;

/// <summary>Slim lookup projection of dbo.Partner, for FK dropdowns.</summary>
public class PartnerLookup
{
    public short Pkid { get; set; }
    public string Name { get; set; } = string.Empty;
}
