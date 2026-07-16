import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '@core/services/auth.service';

/** Shown when a server (5xx) error carries no safe message of its own. */
const GENERIC_SERVER_ERROR = '發生未預期的錯誤，請稍後再試。';

/**
 * Attaches the session bearer token to every outgoing request and centralises HTTP error handling:
 * a 401 tears down the session and returns the user to the login page; a server (5xx) error raises a
 * friendly toast using the safe message from the response body. All other statuses (validation 400,
 * 403, 404, 409, …) pass through untouched so the calling component can surface them on the form.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const messageService = inject(MessageService);

  const token = auth.token;
  const authed = token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : req;

  return next(authed).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status === 401) {
        auth.clearSession();
        void router.navigate(['/login']);
      } else if (error.status >= 500) {
        // The backend's global handler returns a safe, generic message; fall back if it's absent.
        const detail = (error.error?.detail as string | undefined) ?? GENERIC_SERVER_ERROR;
        messageService.add({ severity: 'error', summary: '系統錯誤', detail });
      }
      return throwError(() => error);
    }),
  );
};
