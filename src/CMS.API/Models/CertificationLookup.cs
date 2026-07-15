namespace CMS.API.Models;

/// <summary>Slim lookup projection of dbo.Certification, for the Course N-N multiselect.</summary>
public class CertificationLookup
{
    public int Pkid { get; set; }
    public string Title { get; set; } = string.Empty;
    public short PartnerPkid { get; set; }
}
