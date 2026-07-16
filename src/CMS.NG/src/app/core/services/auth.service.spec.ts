import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router } from '@angular/router';

import { environment } from '@env';
import { AuthProfile } from '@core/models/auth.model';
import { AuthService } from './auth.service';

const ROLE_CLAIM = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';

/** Build an unsigned JWT whose payload carries the given roles (display-only decoding). */
function tokenWithRoles(roles: string[]): string {
  const payload = { [ROLE_CLAIM]: roles };
  const b64 = btoa(JSON.stringify(payload))
    .replace(/\+/g, '-')
    .replace(/\//g, '_')
    .replace(/=+$/, '');
  return `eyJhbGciOiJub25lIn0.${b64}.sig`;
}

describe('AuthService', () => {
  const loginUrl = `${environment.apiBaseUrl}/Auth/login`;

  let router: jasmine.SpyObj<Router>;

  function setup(): { service: AuthService; httpMock: HttpTestingController } {
    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    TestBed.configureTestingModule({
      providers: [
        AuthService,
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Router, useValue: router },
      ],
    });

    return {
      service: TestBed.inject(AuthService),
      httpMock: TestBed.inject(HttpTestingController),
    };
  }

  beforeEach(() => sessionStorage.clear());
  afterEach(() => sessionStorage.clear());

  it('stores the profile in SESSION storage on login', () => {
    const { service, httpMock } = setup();
    const profile: AuthProfile = {
      userId: 'helen',
      userName: 'Helen Chen',
      accessToken: tokenWithRoles(['Admin']),
    };

    service.login({ userId: 'helen', password: 'pw' }).subscribe();

    const req = httpMock.expectOne(loginUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ userId: 'helen', password: 'pw' });
    req.flush(profile);

    expect(sessionStorage.getItem('cms-auth-profile')).toBe(JSON.stringify(profile));
    expect(localStorage.getItem('cms-auth-profile')).toBeNull();
    expect(service.isAuthenticated()).toBeTrue();
    expect(service.userName()).toBe('Helen Chen');
    expect(service.token).toBe(profile.accessToken);
    httpMock.verify();
  });

  it('reports isAdmin only when the token roles include "Admin"', () => {
    const { service, httpMock } = setup();

    service.login({ userId: 'helen', password: 'pw' }).subscribe();
    httpMock
      .expectOne(loginUrl)
      .flush({ userId: 'helen', userName: 'Helen', accessToken: tokenWithRoles(['Editor']) });
    expect(service.isAdmin()).toBeFalse();

    service.login({ userId: 'boss', password: 'pw' }).subscribe();
    httpMock
      .expectOne(loginUrl)
      .flush({ userId: 'boss', userName: 'Boss', accessToken: tokenWithRoles(['Editor', 'Admin']) });
    expect(service.isAdmin()).toBeTrue();
    httpMock.verify();
  });

  it('hydrates the profile from session storage on construction', () => {
    const profile: AuthProfile = {
      userId: 'helen',
      userName: 'Helen Chen',
      accessToken: tokenWithRoles(['Admin']),
    };
    sessionStorage.setItem('cms-auth-profile', JSON.stringify(profile));

    const { service } = setup();

    expect(service.isAuthenticated()).toBeTrue();
    expect(service.isAdmin()).toBeTrue();
  });

  it('updateProfile renames the user in session storage and the shell, keeping the token', () => {
    const { service, httpMock } = setup();
    const profile: AuthProfile = {
      userId: 'helen',
      userName: 'Helen Chen',
      accessToken: tokenWithRoles(['Admin']),
    };
    service.login({ userId: 'helen', password: 'pw' }).subscribe();
    httpMock.expectOne(loginUrl).flush(profile);

    service.updateProfile('Helen Wu').subscribe();

    const req = httpMock.expectOne(`${environment.apiBaseUrl}/Auth/profile`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({ userName: 'Helen Wu' });
    req.flush({ userId: 'helen', userName: 'Helen Wu' });

    // Shell signal + session storage now show the new name...
    expect(service.userName()).toBe('Helen Wu');
    expect(JSON.parse(sessionStorage.getItem('cms-auth-profile')!).userName).toBe('Helen Wu');
    // ...while the token (and therefore the roles/session) is untouched.
    expect(service.token).toBe(profile.accessToken);
    expect(service.isAdmin()).toBeTrue();
    httpMock.verify();
  });

  it('changePassword POSTs the three fields and keeps the session untouched', () => {
    const { service, httpMock } = setup();
    const profile: AuthProfile = {
      userId: 'helen',
      userName: 'Helen Chen',
      accessToken: tokenWithRoles(['Admin']),
    };
    service.login({ userId: 'helen', password: 'pw' }).subscribe();
    httpMock.expectOne(loginUrl).flush(profile);

    service
      .changePassword({
        currentPassword: 'OldPa55!',
        newPassword: 'NewPa55word!',
        confirmPassword: 'NewPa55word!',
      })
      .subscribe();

    const req = httpMock.expectOne(`${environment.apiBaseUrl}/Auth/change-password`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({
      currentPassword: 'OldPa55!',
      newPassword: 'NewPa55word!',
      confirmPassword: 'NewPa55word!',
    });
    req.flush(null);

    // The session/token is unchanged by a password change.
    expect(service.token).toBe(profile.accessToken);
    expect(service.userName()).toBe('Helen Chen');
    httpMock.verify();
  });

  it('logout clears session storage and redirects to /login', () => {
    const { service } = setup();
    sessionStorage.setItem('cms-auth-profile', 'x');

    service.logout();

    expect(sessionStorage.getItem('cms-auth-profile')).toBeNull();
    expect(service.isAuthenticated()).toBeFalse();
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });

  it('clearSession drops the profile without navigating', () => {
    const { service, httpMock } = setup();
    service.login({ userId: 'helen', password: 'pw' }).subscribe();
    httpMock
      .expectOne(loginUrl)
      .flush({ userId: 'helen', userName: 'Helen', accessToken: tokenWithRoles(['Admin']) });

    service.clearSession();

    expect(service.isAuthenticated()).toBeFalse();
    expect(sessionStorage.getItem('cms-auth-profile')).toBeNull();
    expect(router.navigate).not.toHaveBeenCalled();
    httpMock.verify();
  });
});
