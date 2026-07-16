import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { environment } from '@env';
import { Course, CourseRequest } from '@core/models/course.model';
import { CourseService } from './course.service';

describe('CourseService', () => {
  const baseUrl = `${environment.apiBaseUrl}/courses`;

  let service: CourseService;
  let httpMock: HttpTestingController;

  const alpha: Course = {
    pkid: 1,
    title: 'Alpha 課程',
    officialTitle: null,
    courseId: 'C001',
    prodCourseId: 'P001',
    friendlyUrl: 'alpha-course',
    displayOrder: 1,
    partnerPkid: 10,
    courseGroupPkid: 20,
    publishStatusPkid: 1,
    scheduleOn: '2026-01-01',
    scheduleOff: '2036-01-01',
    hour: 8,
    listPrice: 10000,
    learningCredit: 1.5,
    material: null,
    objective: null,
    target: null,
    prerequisites: null,
    outline: null,
    towardCertOrExam: null,
    note: null,
    otherInfo: null,
    canRepeat: false,
    partner: { pkid: 10, name: 'Acme' },
    courseGroup: { pkid: 20, description: '認證班' },
    publishStatus: { pkid: 1, description: '已發布' },
    certificationCount: 0,
    jobCategoryCount: 0,
    certifications: [],
    jobCategories: [],
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [CourseService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(CourseService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('GETs all courses', () => {
    let result: Course[] | undefined;
    service.getAll().subscribe((courses) => (result = courses));

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('GET');
    req.flush([alpha]);

    expect(result).toEqual([alpha]);
  });

  it('POSTs the filter to /query', () => {
    const query = { keyword: 'Alpha' };
    let result: Course[] | undefined;
    service.query(query).subscribe((courses) => (result = courses));

    const req = httpMock.expectOne(`${baseUrl}/query`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(query);
    req.flush([alpha]);

    expect(result?.length).toBe(1);
  });

  it('GETs a single course by pkid, with no URL encoding needed', () => {
    let result: Course | undefined;
    service.getById(1).subscribe((course) => (result = course));

    const req = httpMock.expectOne(`${baseUrl}/1`);
    expect(req.request.method).toBe('GET');
    req.flush(alpha);

    expect(result?.title).toBe('Alpha 課程');
  });

  it('POSTs a new course, with pkid = 0 since it is server-generated', () => {
    const request: CourseRequest = {
      pkid: 0,
      title: 'Beta 課程',
      officialTitle: null,
      courseId: 'C002',
      prodCourseId: 'P002',
      friendlyUrl: 'beta-course',
      displayOrder: 2,
      partnerPkid: 10,
      courseGroupPkid: null,
      publishStatusPkid: 2,
      scheduleOn: '2026-02-01',
      scheduleOff: '2036-02-01',
      hour: 16,
      listPrice: 20000,
      learningCredit: 2,
      material: null,
      objective: null,
      target: null,
      prerequisites: null,
      outline: null,
      towardCertOrExam: null,
      note: null,
      otherInfo: null,
      canRepeat: true,
      certificationPkids: [],
      jobCategoryPkids: [],
    };
    service.create(request).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush({ ...alpha, ...request, pkid: 2 });
  });

  it('PUTs an update with the pkid in the body and no route param', () => {
    const request: CourseRequest = {
      pkid: 1,
      title: 'Alpha 課程（修改）',
      officialTitle: null,
      courseId: 'C001',
      prodCourseId: 'P001',
      friendlyUrl: 'alpha-course',
      displayOrder: 1,
      partnerPkid: 10,
      courseGroupPkid: 20,
      publishStatusPkid: 1,
      scheduleOn: '2026-01-01',
      scheduleOff: '2036-01-01',
      hour: 8,
      listPrice: 10000,
      learningCredit: 1.5,
      material: null,
      objective: null,
      target: null,
      prerequisites: null,
      outline: null,
      towardCertOrExam: null,
      note: null,
      otherInfo: null,
      canRepeat: false,
      certificationPkids: [],
      jobCategoryPkids: [],
    };
    service.update(request).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.pkid).toBe(1);
    req.flush({ ...alpha, ...request });
  });

  it('DELETEs by pkid', () => {
    service.delete(1).subscribe();

    const req = httpMock.expectOne(`${baseUrl}/1`);
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
  });

  it('GETs the course sheet PDF as a blob', () => {
    let received: Blob | undefined;
    service.exportPdf(1).subscribe((blob) => (received = blob));

    const req = httpMock.expectOne(`${baseUrl}/1/pdf`);
    expect(req.request.method).toBe('GET');
    expect(req.request.responseType).toBe('blob');
    req.flush(new Blob(['%PDF-fake'], { type: 'application/pdf' }));

    expect(received).toBeInstanceOf(Blob);
  });
});
