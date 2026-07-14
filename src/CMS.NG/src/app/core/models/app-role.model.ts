import { AppUserLookup } from './app-user-lookup.model';

/** Response model — dbo.AppRole (PK = roleId). */
export interface AppRole {
  pkid: number;
  roleId: string;
  roleName: string;
  permissionLevel: number;
  description: string | null;
  /** n-n count from AppUserRole. */
  userCount: number;
  /** Populated on single-record reads only. */
  users: AppUserLookup[];
}

/** Write DTO — roleId is the PK and is immutable after create. */
export interface AppRoleRequest {
  roleId: string;
  roleName: string;
  permissionLevel: number;
  description: string | null;
  /** UserIds assigned to this role. */
  users: string[];
}

/** Search DTO. */
export interface AppRoleQuery {
  keyword?: string | null;
  permissionLevelFrom?: number | null;
  permissionLevelTo?: number | null;
}
