import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { environment } from '@env';
import { Partner, PartnerRequest } from '@core/models/partner.model';
import { PartnerService } from './partner.service';

describe('PartnerService', () => {
  const baseUrl = `${environment.apiBaseUrl}/partners`;

  let service: PartnerService;
  let httpMock: HttpTestingController;

  const acme: Partner = {
    pkid: 1,
    name: 'Acme',
    appKey: 'ACME',
    nameOnPartnerMenu: 'Acme 合作夥伴',
    nameOnCourseDetailPage: 'Acme',
    displayOrder: 1,
    imageFilename: 'acme.png',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [PartnerService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(PartnerService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('GETs all partners', () => {
    let result: Partner[] | undefined;
    service.getAll().subscribe((partners) => (result = partners));

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('GET');
    req.flush([acme]);

    expect(result).toEqual([acme]);
  });

  it('POSTs the filter to /query', () => {
    const query = { keyword: 'Acme' };
    let result: Partner[] | undefined;
    service.query(query).subscribe((partners) => (result = partners));

    const req = httpMock.expectOne(`${baseUrl}/query`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(query);
    req.flush([acme]);

    expect(result?.length).toBe(1);
  });

  it('GETs a single partner by pkid, with no URL encoding needed', () => {
    let result: Partner | undefined;
    service.getById(1).subscribe((partner) => (result = partner));

    const req = httpMock.expectOne(`${baseUrl}/1`);
    expect(req.request.method).toBe('GET');
    req.flush(acme);

    expect(result?.name).toBe('Acme');
  });

  it('POSTs a new partner, with pkid = 0 since it is server-generated', () => {
    const request: PartnerRequest = {
      pkid: 0,
      name: 'Globex',
      appKey: 'GLBX',
      nameOnPartnerMenu: 'Globex 合作夥伴',
      nameOnCourseDetailPage: 'Globex',
      displayOrder: 2,
      imageFilename: null,
    };
    service.create(request).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush({ ...acme, ...request, pkid: 2 });
  });

  it('PUTs an update with the pkid in the body and no route param', () => {
    const request: PartnerRequest = {
      pkid: 1,
      name: 'Acme（修改）',
      appKey: 'ACME',
      nameOnPartnerMenu: 'Acme 合作夥伴',
      nameOnCourseDetailPage: 'Acme',
      displayOrder: 1,
      imageFilename: 'acme.png',
    };
    service.update(request).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.pkid).toBe(1);
    req.flush({ ...acme, ...request });
  });

  it('DELETEs by pkid', () => {
    service.delete(1).subscribe();

    const req = httpMock.expectOne(`${baseUrl}/1`);
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
  });
});
