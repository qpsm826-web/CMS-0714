namespace CMS.API.Models;

/// <summary>Search DTO for dbo.FeaturedPromoItem. The board filters by one training center (the
/// active tab) and one Monday–Sunday week (ScheduleOn range).</summary>
public class FeaturedPromoItemQuery
{
    public short? TrainingCenterPkid { get; set; }

    public DateOnly? ScheduleOnFrom { get; set; }
    public DateOnly? ScheduleOnTo { get; set; }
}
