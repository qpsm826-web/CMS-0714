namespace CMS.API.Models;

/// <summary>Body for POST /api/featuredpromoitems/{id}/move. Direction is +1 (down a slot, e.g.
/// 1 → 2) or -1 (up a slot, e.g. 2 → 1). If the target slot is occupied within the same day and
/// training center, the two rows swap slots; otherwise the row moves into the empty slot.</summary>
public class FeaturedPromoItemMoveRequest
{
    public int Direction { get; set; }
}
