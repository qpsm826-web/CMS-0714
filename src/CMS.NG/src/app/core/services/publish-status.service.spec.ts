import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { environment } from '@env';
import { PublishStatus, PublishStatusRequest } from '@core/models/publish-status.model';
import { PublishStatusService } from './publish-status.service';

describe('PublishStatusService', () => {
  const baseUrl = `${environment.apiBaseUrl}/publishstatuses`;

  let service: PublishStatusService;
  let httpMock: HttpTestingController;

  const draft: PublishStatus = {
    pkid: 1,
    description: '草稿',
    isDraft: true,
    isPublished: false,
    isDiscontinued: false,
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [PublishStatusService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(PublishStatusService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('GETs all statuses', () => {
    let result: PublishStatus[] | undefined;
    service.getAll().subscribe((statuses) => (result = statuses));

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('GET');
    req.flush([draft]);

    expect(result).toEqual([draft]);
  });

  it('POSTs the filter to /query', () => {
    const query = { keyword: '草稿', isDraft: true };
    let result: PublishStatus[] | undefined;
    service.query(query).subscribe((statuses) => (result = statuses));

    const req = httpMock.expectOne(`${baseUrl}/query`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(query);
    req.flush([draft]);

    expect(result?.length).toBe(1);
  });

  it('GETs a single status by pkid, with no URL encoding needed', () => {
    let result: PublishStatus | undefined;
    service.getById(1).subscribe((status) => (result = status));

    const req = httpMock.expectOne(`${baseUrl}/1`);
    expect(req.request.method).toBe('GET');
    req.flush(draft);

    expect(result?.description).toBe('草稿');
  });

  it('POSTs a new status, including the client-supplied pkid', () => {
    const request: PublishStatusRequest = {
      pkid: 3,
      description: '已停用',
      isDraft: false,
      isPublished: false,
      isDiscontinued: true,
    };
    service.create(request).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush({ ...draft, ...request });
  });

  it('PUTs an update with the pkid in the body and no route param', () => {
    const request: PublishStatusRequest = {
      pkid: 1,
      description: '草稿（修改）',
      isDraft: true,
      isPublished: false,
      isDiscontinued: false,
    };
    service.update(request).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.pkid).toBe(1);
    req.flush({ ...draft, ...request });
  });

  it('DELETEs by pkid', () => {
    service.delete(3).subscribe();

    const req = httpMock.expectOne(`${baseUrl}/3`);
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
  });
});
