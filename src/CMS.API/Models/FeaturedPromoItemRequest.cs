using System.ComponentModel.DataAnnotations;

namespace CMS.API.Models;

/// <summary>Write DTO for dbo.FeaturedPromoItem. Pkid is IDENTITY — ignored on create
/// (server-generated via SCOPE_IDENTITY()), present only so PUT can carry it in the body.
/// PromoCode is resolved to PromotionPkid on the client before the request is sent, so it never
/// crosses the API boundary here.</summary>
public class FeaturedPromoItemRequest
{
    public int Pkid { get; set; }

    public DateOnly ScheduleOn { get; set; }

    public short TrainingCenterPkid { get; set; }

    public byte Slot { get; set; }

    public int PromotionPkid { get; set; }

    [Required]
    [StringLength(100)]
    public string Topic { get; set; } = string.Empty;

    [Required]
    [StringLength(300)]
    public string Description { get; set; } = string.Empty;
}
