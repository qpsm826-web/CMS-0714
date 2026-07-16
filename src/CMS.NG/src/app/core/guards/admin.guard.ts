import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '@core/services/auth.service';

/**
 * Restricts the 系統管理 Admin areas (AppRole / AppUser / PublishStatus) to Admin users. A non-Admin
 * who reaches one of these routes by direct URL is redirected to a page they can use (/courses).
 * The API already enforces this with [Authorize(Roles="Admin")]; this guard just stops the SPA from
 * opening an admin screen whose requests would only 403.
 */
export const adminGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return auth.isAdmin() ? true : router.createUrlTree(['/courses']);
};
