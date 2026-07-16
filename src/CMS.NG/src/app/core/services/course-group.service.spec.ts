import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { environment } from '@env';
import { CourseGroup, CourseGroupRequest } from '@core/models/course-group.model';
import { CourseGroupService } from './course-group.service';

describe('CourseGroupService', () => {
  const baseUrl = `${environment.apiBaseUrl}/course-groups`;

  let service: CourseGroupService;
  let httpMock: HttpTestingController;

  const certification: CourseGroup = {
    pkid: 1,
    description: '認證班',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [CourseGroupService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(CourseGroupService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('GETs all course groups', () => {
    let result: CourseGroup[] | undefined;
    service.getAll().subscribe((courseGroups) => (result = courseGroups));

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('GET');
    req.flush([certification]);

    expect(result).toEqual([certification]);
  });

  it('POSTs the filter to /query', () => {
    const query = { keyword: '認證' };
    let result: CourseGroup[] | undefined;
    service.query(query).subscribe((courseGroups) => (result = courseGroups));

    const req = httpMock.expectOne(`${baseUrl}/query`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(query);
    req.flush([certification]);

    expect(result?.length).toBe(1);
  });

  it('GETs a single course group by pkid, with no URL encoding needed', () => {
    let result: CourseGroup | undefined;
    service.getById(1).subscribe((courseGroup) => (result = courseGroup));

    const req = httpMock.expectOne(`${baseUrl}/1`);
    expect(req.request.method).toBe('GET');
    req.flush(certification);

    expect(result?.description).toBe('認證班');
  });

  it('POSTs a new course group, with pkid = 0 since it is server-generated', () => {
    const request: CourseGroupRequest = {
      pkid: 0,
      description: '養成班',
    };
    service.create(request).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush({ ...certification, ...request, pkid: 2 });
  });

  it('PUTs an update with the pkid in the body and no route param', () => {
    const request: CourseGroupRequest = {
      pkid: 1,
      description: '認證班（修改）',
    };
    service.update(request).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.pkid).toBe(1);
    req.flush({ ...certification, ...request });
  });

  it('DELETEs by pkid', () => {
    service.delete(1).subscribe();

    const req = httpMock.expectOne(`${baseUrl}/1`);
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
  });
});
