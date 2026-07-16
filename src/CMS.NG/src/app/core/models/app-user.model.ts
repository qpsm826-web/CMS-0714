import { AppRoleLookup } from './app-role-lookup.model';

/** Response model — dbo.AppUser (PK = userId). PasswordHash is never sent to the client. */
export interface AppUser {
  pkid: number;
  userId: string;
  userName: string;
  isActive: boolean;
  /** UTC datetime string; append 'Z' before display. Null until the password is first set. */
  passwordUpdatedTime: string | null;
  /** n-n count from AppUserRole. */
  roleCount: number;
  /** Populated on single-record reads only. */
  roles: AppRoleLookup[];
}

/** Write DTO — userId is the PK and is immutable after create. No password field. */
export interface AppUserRequest {
  userId: string;
  userName: string;
  isActive: boolean;
  /** RoleIds assigned to this user. */
  roles: string[];
}

/** Search DTO. */
export interface AppUserQuery {
  keyword?: string | null;
  /** Tri-state: null = all, true = 啟用, false = 停用. */
  isActive?: boolean | null;
}
