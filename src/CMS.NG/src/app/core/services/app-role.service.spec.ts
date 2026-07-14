import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { environment } from '@env';
import { AppRole, AppRoleRequest } from '@core/models/app-role.model';
import { AppRoleService } from './app-role.service';

describe('AppRoleService', () => {
  const baseUrl = `${environment.apiBaseUrl}/approles`;

  let service: AppRoleService;
  let httpMock: HttpTestingController;

  const admin: AppRole = {
    pkid: 1,
    roleId: 'Admin',
    roleName: 'Administrator',
    permissionLevel: 1,
    description: '系統管理員',
    userCount: 3,
    users: [],
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [AppRoleService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(AppRoleService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('GETs all roles', () => {
    let result: AppRole[] | undefined;
    service.getAll().subscribe((roles) => (result = roles));

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('GET');
    req.flush([admin]);

    expect(result).toEqual([admin]);
  });

  it('POSTs the filter to /query', () => {
    const query = { keyword: 'admin', permissionLevelFrom: 1, permissionLevelTo: 10 };
    let result: AppRole[] | undefined;
    service.query(query).subscribe((roles) => (result = roles));

    const req = httpMock.expectOne(`${baseUrl}/query`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(query);
    req.flush([admin]);

    expect(result?.length).toBe(1);
  });

  it('GETs a single role by roleId', () => {
    let result: AppRole | undefined;
    service.getById('Admin').subscribe((role) => (result = role));

    const req = httpMock.expectOne(`${baseUrl}/Admin`);
    expect(req.request.method).toBe('GET');
    req.flush(admin);

    expect(result?.roleName).toBe('Administrator');
  });

  it('URL-encodes the string PK', () => {
    service.getById('Power User').subscribe();

    const req = httpMock.expectOne(`${baseUrl}/Power%20User`);
    expect(req.request.method).toBe('GET');
    req.flush(admin);
  });

  it('POSTs a new role', () => {
    const request: AppRoleRequest = {
      roleId: 'Editor',
      roleName: 'Editor',
      permissionLevel: 50,
      description: '編輯',
      users: ['helen'],
    };
    service.create(request).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush({ ...admin, roleId: 'Editor' });
  });

  it('PUTs an update with the pkid in the body and no route param', () => {
    const request: AppRoleRequest = {
      roleId: 'Admin',
      roleName: 'Administrator v2',
      permissionLevel: 1,
      description: null,
      users: ['helen', 'Jenny_Tsao'],
    };
    service.update(request).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.roleId).toBe('Admin');
    expect(req.request.body.users).toEqual(['helen', 'Jenny_Tsao']);
    req.flush(admin);
  });

  it('DELETEs by roleId', () => {
    service.delete('Editor').subscribe();

    const req = httpMock.expectOne(`${baseUrl}/Editor`);
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
  });
});
