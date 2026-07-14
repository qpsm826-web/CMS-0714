/** Slim lookup projection of dbo.AppUser. */
export interface AppUserLookup {
  userId: string;
  userName: string;
  isActive: boolean;
  /** Server-computed display label, e.g. "Miles Sun (miles@uuu.com.tw)". */
  label: string;
}
