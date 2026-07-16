/** Slim lookup projection of dbo.Promotion2, resolved from a typed PromoCode. */
export interface PromotionLookup {
  pkid: number;
  promoCode: string;
  topic: string;
  description: string;
}
