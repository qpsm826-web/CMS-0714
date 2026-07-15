import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '@env';
import {
  AuthProfile,
  ChangePasswordRequest,
  LoginRequest,
  ProfileResponse,
} from '@core/models/auth.model';
import { extractRoles } from '@core/utils/jwt.util';

/** Session-storage key holding the signed-in profile (cleared on logout / 401). */
const STORAGE_KEY = 'cms-auth-profile';

/** The role name that unlocks the 系統管理 Admin menu. */
export const ADMIN_ROLE = 'Admin';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly baseUrl = `${environment.apiBaseUrl}/Auth`;

  /** Source of truth for auth state; hydrated from session storage on construction. */
  private readonly profileSignal = signal<AuthProfile | null>(this.readProfile());

  readonly profile = this.profileSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.profileSignal() !== null);
  readonly userId = computed(() => this.profileSignal()?.userId ?? null);
  readonly userName = computed(() => this.profileSignal()?.userName ?? null);
  readonly roles = computed(() => extractRoles(this.profileSignal()?.accessToken));
  readonly isAdmin = computed(() => this.roles().includes(ADMIN_ROLE));

  /** The raw bearer token, or null when signed out. Read synchronously by the interceptor. */
  get token(): string | null {
    return this.profileSignal()?.accessToken ?? null;
  }

  /** POST credentials; on success the profile is persisted to session storage. */
  login(request: LoginRequest): Observable<AuthProfile> {
    return this.http
      .post<AuthProfile>(`${this.baseUrl}/login`, request)
      .pipe(tap((profile) => this.setProfile(profile)));
  }

  /**
   * Rename the signed-in user. The backend takes the UserId from the JWT, so only the current
   * user can be renamed. On success the stored profile's UserName is refreshed in place — the
   * token is kept, so role claims and the session are untouched — and the app shell re-renders.
   */
  updateProfile(userName: string): Observable<ProfileResponse> {
    return this.http
      .put<ProfileResponse>(`${this.baseUrl}/profile`, { userName })
      .pipe(tap((response) => this.applyUserName(response.userName)));
  }

  /**
   * Change the signed-in user's password. The backend takes the UserId from the JWT, re-verifies
   * the current password and complexity, and stores only the hash — nothing sensitive is returned,
   * and the session/token is untouched, so no local state changes on success.
   */
  changePassword(request: ChangePasswordRequest): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/change-password`, request);
  }

  /** Clear the session and return to the login page (user-initiated). */
  logout(): void {
    this.clearSession();
    void this.router.navigate(['/login']);
  }

  /** Drop the stored session without navigating (used by the 401 interceptor). */
  clearSession(): void {
    sessionStorage.removeItem(STORAGE_KEY);
    this.profileSignal.set(null);
  }

  /** Refresh the stored UserName while keeping the current token/session. No-op if signed out. */
  private applyUserName(userName: string): void {
    const current = this.profileSignal();
    if (current) {
      this.setProfile({ ...current, userName });
    }
  }

  private setProfile(profile: AuthProfile): void {
    sessionStorage.setItem(STORAGE_KEY, JSON.stringify(profile));
    this.profileSignal.set(profile);
  }

  private readProfile(): AuthProfile | null {
    const raw = sessionStorage.getItem(STORAGE_KEY);
    if (!raw) {
      return null;
    }
    try {
      return JSON.parse(raw) as AuthProfile;
    } catch {
      return null;
    }
  }
}
