namespace CMS.API.Models;

/// <summary>Response model for dbo.FeaturedPromoItem (PK = pkid, int IDENTITY).
/// A featured promo occupies one (ScheduleOn, TrainingCenter, Slot) cell — that trio is a unique
/// key. <see cref="PromoCode"/> is joined from dbo.Promotion2; Promotion_pkid is NOT NULL, so the
/// join is inner and PromoCode is always present (a flat column, not a nav object).</summary>
public class FeaturedPromoItem
{
    public int Pkid { get; set; }
    public DateOnly ScheduleOn { get; set; }
    public short TrainingCenterPkid { get; set; }
    public byte Slot { get; set; }
    public int PromotionPkid { get; set; }
    public string Topic { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>Promotion2.PromoCode, looked up via Promotion_pkid. Read-only (never written back).</summary>
    public string PromoCode { get; set; } = string.Empty;
}
