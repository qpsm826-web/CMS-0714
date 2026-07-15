namespace CMS.API.Models;

/// <summary>Slim lookup projection of dbo.TrainingCenter, for the promo board's training-center tabs.</summary>
public class TrainingCenterLookup
{
    public short Pkid { get; set; }
    public string Name { get; set; } = string.Empty;
}
