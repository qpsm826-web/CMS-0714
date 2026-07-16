import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router } from '@angular/router';

import { AuthService } from '@core/services/auth.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let router: jasmine.SpyObj<Router>;
  let auth: { token: string | null; clearSession: jasmine.Spy };

  function setup(token: string | null): void {
    auth = { token, clearSession: jasmine.createSpy('clearSession') };
    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: auth },
        { provide: Router, useValue: router },
      ],
    });

    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  }

  afterEach(() => httpMock.verify());

  it('attaches the bearer token to outgoing requests', () => {
    setup('abc.def.ghi');

    http.get('/api/approles').subscribe();

    const req = httpMock.expectOne('/api/approles');
    expect(req.request.headers.get('Authorization')).toBe('Bearer abc.def.ghi');
    req.flush([]);
  });

  it('leaves the Authorization header off when there is no token', () => {
    setup(null);

    http.get('/api/approles').subscribe();

    const req = httpMock.expectOne('/api/approles');
    expect(req.request.headers.has('Authorization')).toBeFalse();
    req.flush([]);
  });

  it('clears the session and redirects to /login on a 401', () => {
    setup('abc.def.ghi');

    http.get('/api/approles').subscribe({ next: () => {}, error: () => {} });

    const req = httpMock.expectOne('/api/approles');
    req.flush('nope', { status: 401, statusText: 'Unauthorized' });

    expect(auth.clearSession).toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });

  it('does not clear the session on non-401 errors', () => {
    setup('abc.def.ghi');

    http.get('/api/approles').subscribe({ next: () => {}, error: () => {} });

    const req = httpMock.expectOne('/api/approles');
    req.flush('boom', { status: 500, statusText: 'Server Error' });

    expect(auth.clearSession).not.toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();
  });
});
