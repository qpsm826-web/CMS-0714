namespace CMS.API.Models;

/// <summary>Slim lookup projection of dbo.Promotion2, keyed by PromoCode. Returned when the promo
/// board resolves a typed PromoCode into a Promotion_pkid (and optionally prefills Topic/Description).</summary>
public class PromotionLookup
{
    public int Pkid { get; set; }
    public string PromoCode { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
