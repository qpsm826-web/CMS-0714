import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { MessageService } from 'primeng/api';

import { AuthService } from '@core/services/auth.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let router: jasmine.SpyObj<Router>;
  let messageService: jasmine.SpyObj<MessageService>;
  let auth: { token: string | null; clearSession: jasmine.Spy };

  function setup(token: string | null): void {
    auth = { token, clearSession: jasmine.createSpy('clearSession') };
    router = jasmine.createSpyObj<Router>('Router', ['navigate']);
    messageService = jasmine.createSpyObj<MessageService>('MessageService', ['add']);

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: auth },
        { provide: Router, useValue: router },
        { provide: MessageService, useValue: messageService },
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

  it('clears the session and redirects to /login on a 401, without a toast', () => {
    setup('abc.def.ghi');

    http.get('/api/approles').subscribe({ next: () => {}, error: () => {} });

    const req = httpMock.expectOne('/api/approles');
    req.flush('nope', { status: 401, statusText: 'Unauthorized' });

    expect(auth.clearSession).toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
    expect(messageService.add).not.toHaveBeenCalled();
  });

  it('shows a friendly toast on a 500 using the safe message from the response body', () => {
    setup('abc.def.ghi');

    let caught: unknown;
    http.get('/api/approles').subscribe({ next: () => {}, error: (e) => (caught = e) });

    const req = httpMock.expectOne('/api/approles');
    req.flush(
      { status: 500, title: 'Internal Server Error', detail: '發生未預期的錯誤，請稍後再試。' },
      { status: 500, statusText: 'Server Error' },
    );

    expect(messageService.add).toHaveBeenCalledWith(
      jasmine.objectContaining({ severity: 'error', detail: '發生未預期的錯誤，請稍後再試。' }),
    );
    // The session is untouched and the error still propagates to the caller.
    expect(auth.clearSession).not.toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();
    expect(caught).toBeTruthy();
  });

  it('falls back to a generic toast message when a 5xx body has no detail', () => {
    setup('abc.def.ghi');

    http.get('/api/approles').subscribe({ next: () => {}, error: () => {} });

    const req = httpMock.expectOne('/api/approles');
    req.flush('boom', { status: 503, statusText: 'Service Unavailable' });

    expect(messageService.add).toHaveBeenCalledWith(
      jasmine.objectContaining({ severity: 'error', detail: '發生未預期的錯誤，請稍後再試。' }),
    );
  });

  it('passes validation (400) errors through untouched for the form to surface', () => {
    setup('abc.def.ghi');

    http.get('/api/approles').subscribe({ next: () => {}, error: () => {} });

    const req = httpMock.expectOne('/api/approles');
    req.flush({ errors: { roleId: ['必填'] } }, { status: 400, statusText: 'Bad Request' });

    expect(auth.clearSession).not.toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();
    expect(messageService.add).not.toHaveBeenCalled();
  });
});
