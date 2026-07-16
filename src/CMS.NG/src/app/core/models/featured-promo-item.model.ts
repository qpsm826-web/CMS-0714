/** Response model — dbo.FeaturedPromoItem (PK = pkid, int IDENTITY).
 * A row occupies one (scheduleOn, trainingCenterPkid, slot) cell. `promoCode` is joined from
 * dbo.Promotion2 (read-only — resolved back to promotionPkid before a write). */
export interface FeaturedPromoItem {
  pkid: number;
  scheduleOn: string;
  trainingCenterPkid: number;
  slot: number;
  promotionPkid: number;
  topic: string;
  description: string;
  promoCode: string;
}

/** Write DTO. Pkid is IDENTITY — ignored on create, immutable after. */
export interface FeaturedPromoItemRequest {
  pkid: number;
  scheduleOn: string;
  trainingCenterPkid: number;
  slot: number;
  promotionPkid: number;
  topic: string;
  description: string;
}

/** Search DTO — one training center (tab) and one Monday–Sunday week. */
export interface FeaturedPromoItemQuery {
  trainingCenterPkid?: number | null;
  scheduleOnFrom?: string | null;
  scheduleOnTo?: string | null;
}

/** Body for the slot-move endpoint: +1 moves down (1 → 2), -1 moves up (2 → 1). */
export interface FeaturedPromoItemMoveRequest {
  direction: number;
}
