using CMS.API.Models;

namespace CMS.API.Repositories;

public interface IFeaturedPromoItemRepository
{
    Task<IEnumerable<FeaturedPromoItem>> GetAllAsync();
    Task<IEnumerable<FeaturedPromoItem>> QueryAsync(FeaturedPromoItemQuery query);
    Task<FeaturedPromoItem?> GetByIdAsync(int pkid);
    Task<FeaturedPromoItem> CreateAsync(FeaturedPromoItemRequest request);
    Task<FeaturedPromoItem?> UpdateAsync(FeaturedPromoItemRequest request);
    Task<bool> DeleteAsync(int pkid);

    /// <summary>True when another row already occupies (ScheduleOn, TrainingCenter, Slot) — the
    /// unique key IX_FeaturedPromoItem_UniqueDateLocSlot. Excludes the row identified by
    /// <paramref name="excludePkid"/> (0 on create) so an unchanged edit is not a conflict.</summary>
    Task<bool> SlotTakenAsync(DateOnly scheduleOn, short trainingCenterPkid, byte slot, int excludePkid);

    /// <summary>Move a row up/down a slot within its own day + training center, swapping with the
    /// occupant of the target slot when one exists. Returns false when the row does not exist.</summary>
    Task<bool> MoveSlotAsync(int pkid, int direction);
}
