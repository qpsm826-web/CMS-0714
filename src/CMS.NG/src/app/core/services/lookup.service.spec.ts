import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { environment } from '@env';
import { AppUserLookup } from '@core/models/app-user-lookup.model';
import { PublishStatusLookup } from '@core/models/publish-status-lookup.model';
import { PartnerLookup } from '@core/models/partner-lookup.model';
import { CourseGroupLookup } from '@core/models/course-group-lookup.model';
import { CertificationLookup } from '@core/models/certification-lookup.model';
import { JobCategoryLookup } from '@core/models/job-category-lookup.model';
import { CourseLookup } from '@core/models/course-lookup.model';
import { LookupService } from './lookup.service';

describe('LookupService', () => {
  let service: LookupService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [LookupService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(LookupService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('GETs the AppUser lookup list', () => {
    const users: AppUserLookup[] = [
      { userId: 'helen', userName: 'helen', isActive: true, label: 'helen (helen)' },
    ];

    let result: AppUserLookup[] | undefined;
    service.getAppUsers().subscribe((r) => (result = r));

    const req = httpMock.expectOne(`${environment.apiBaseUrl}/lookups/appusers`);
    expect(req.request.method).toBe('GET');
    req.flush(users);

    expect(result).toEqual(users);
  });

  it('GETs the PublishStatus lookup list', () => {
    const statuses: PublishStatusLookup[] = [{ pkid: 1, description: '草稿' }];

    let result: PublishStatusLookup[] | undefined;
    service.getPublishStatuses().subscribe((r) => (result = r));

    const req = httpMock.expectOne(`${environment.apiBaseUrl}/lookups/publish-statuses`);
    expect(req.request.method).toBe('GET');
    req.flush(statuses);

    expect(result).toEqual(statuses);
  });

  it('GETs the Partner lookup list', () => {
    const partners: PartnerLookup[] = [{ pkid: 1, name: 'Acme' }];

    let result: PartnerLookup[] | undefined;
    service.getPartners().subscribe((r) => (result = r));

    const req = httpMock.expectOne(`${environment.apiBaseUrl}/lookups/partners`);
    expect(req.request.method).toBe('GET');
    req.flush(partners);

    expect(result).toEqual(partners);
  });

  it('GETs the CourseGroup lookup list', () => {
    const courseGroups: CourseGroupLookup[] = [{ pkid: 1, description: '認證班' }];

    let result: CourseGroupLookup[] | undefined;
    service.getCourseGroups().subscribe((r) => (result = r));

    const req = httpMock.expectOne(`${environment.apiBaseUrl}/lookups/course-groups`);
    expect(req.request.method).toBe('GET');
    req.flush(courseGroups);

    expect(result).toEqual(courseGroups);
  });

  it('GETs the Certification lookup list', () => {
    const certifications: CertificationLookup[] = [{ pkid: 1, title: 'MCSA', partnerPkid: 10 }];

    let result: CertificationLookup[] | undefined;
    service.getCertifications().subscribe((r) => (result = r));

    const req = httpMock.expectOne(`${environment.apiBaseUrl}/lookups/certifications`);
    expect(req.request.method).toBe('GET');
    req.flush(certifications);

    expect(result).toEqual(certifications);
  });

  it('GETs the JobCategory lookup list', () => {
    const jobCategories: JobCategoryLookup[] = [{ pkid: 1, description: 'IT 管理' }];

    let result: JobCategoryLookup[] | undefined;
    service.getJobCategories().subscribe((r) => (result = r));

    const req = httpMock.expectOne(`${environment.apiBaseUrl}/lookups/job-categories`);
    expect(req.request.method).toBe('GET');
    req.flush(jobCategories);

    expect(result).toEqual(jobCategories);
  });

  it('GETs the Course lookup list', () => {
    const courses: CourseLookup[] = [{ pkid: 1, courseId: 'C001', title: 'Alpha 課程' }];

    let result: CourseLookup[] | undefined;
    service.getCourses().subscribe((r) => (result = r));

    const req = httpMock.expectOne(`${environment.apiBaseUrl}/lookups/courses`);
    expect(req.request.method).toBe('GET');
    req.flush(courses);

    expect(result).toEqual(courses);
  });
});
