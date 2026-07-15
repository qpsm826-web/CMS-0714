/** Slim lookup projection of dbo.AppRole, used for the user's role multiselect. */
export interface AppRoleLookup {
  roleId: string;
  roleName: string;
  permissionLevel: number;
  /** Server-computed display label, e.g. "Administrator (Admin)". */
  label: string;
}
