import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { environment } from '@env';
import { AppUser, AppUserRequest } from '@core/models/app-user.model';
import { AppUserService } from './app-user.service';

describe('AppUserService', () => {
  const baseUrl = `${environment.apiBaseUrl}/appusers`;

  let service: AppUserService;
  let httpMock: HttpTestingController;

  const helen: AppUser = {
    pkid: 1,
    userId: 'helen',
    userName: 'Helen Chen',
    isActive: true,
    passwordUpdatedTime: '2026-01-01T00:00:00',
    roleCount: 2,
    roles: [],
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [AppUserService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(AppUserService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('GETs all users', () => {
    let result: AppUser[] | undefined;
    service.getAll().subscribe((users) => (result = users));

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('GET');
    req.flush([helen]);

    expect(result).toEqual([helen]);
  });

  it('POSTs the filter to /query', () => {
    const query = { keyword: 'helen', isActive: true };
    let result: AppUser[] | undefined;
    service.query(query).subscribe((users) => (result = users));

    const req = httpMock.expectOne(`${baseUrl}/query`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(query);
    req.flush([helen]);

    expect(result?.length).toBe(1);
  });

  it('GETs a single user by userId', () => {
    let result: AppUser | undefined;
    service.getById('helen').subscribe((user) => (result = user));

    const req = httpMock.expectOne(`${baseUrl}/helen`);
    expect(req.request.method).toBe('GET');
    req.flush(helen);

    expect(result?.userName).toBe('Helen Chen');
  });

  it('URL-encodes the string PK in getById', () => {
    service.getById('miles@uuu.com.tw').subscribe();

    const req = httpMock.expectOne(`${baseUrl}/miles%40uuu.com.tw`);
    expect(req.request.method).toBe('GET');
    req.flush(helen);
  });

  it('POSTs a new user', () => {
    const request: AppUserRequest = {
      userId: 'editor',
      userName: 'Ed Itor',
      isActive: true,
      roles: ['Admin'],
    };
    service.create(request).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush({ ...helen, userId: 'editor' });
  });

  it('PUTs an update with the pkid in the body and no route param', () => {
    const request: AppUserRequest = {
      userId: 'helen',
      userName: 'Helen C.',
      isActive: false,
      roles: ['Admin', 'User'],
    };
    service.update(request).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.userId).toBe('helen');
    expect(req.request.body.roles).toEqual(['Admin', 'User']);
    req.flush(helen);
  });

  it('DELETEs by userId, URL-encoding the string PK', () => {
    service.delete('miles@uuu.com.tw').subscribe();

    const req = httpMock.expectOne(`${baseUrl}/miles%40uuu.com.tw`);
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
  });

  it('POSTs to the reset-password endpoint, URL-encoding the string PK', () => {
    service.resetPassword('miles@uuu.com.tw').subscribe();

    const req = httpMock.expectOne(`${baseUrl}/miles%40uuu.com.tw/reset-password`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toBeNull();
    req.flush(null);
  });
});
