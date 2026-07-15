import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { MessageService } from 'primeng/api';

import { Course } from '@core/models/course.model';
import { CourseService } from '@core/services/course.service';
import { CourseDetail } from './course-detail';

describe('CourseDetail', () => {
  let fixture: ComponentFixture<CourseDetail>;
  let service: jasmine.SpyObj<CourseService>;
  let router: jasmine.SpyObj<Router>;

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
    certificationCount: 1,
    jobCategoryCount: 1,
    certifications: [{ pkid: 1, title: 'MCSA', partnerPkid: 10 }],
    jobCategories: [{ pkid: 1, description: 'IT 管理' }],
  };

  beforeEach(async () => {
    service = jasmine.createSpyObj<CourseService>('CourseService', ['getById']);
    service.getById.and.returnValue(of(alpha));
    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [CourseDetail],
      providers: [
        provideNoopAnimations(),
        { provide: CourseService, useValue: service },
        { provide: Router, useValue: router },
        MessageService,
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CourseDetail);
    fixture.componentRef.setInput('id', '1');
    fixture.detectChanges();
  });

  it('loads the course named by the route param, converting it to a number', () => {
    expect(service.getById).toHaveBeenCalledWith(1);
  });

  it('renders the course fields read-only, including nav objects and n-n chips', () => {
    const text = fixture.nativeElement.textContent;
    expect(
      fixture.nativeElement.querySelector('[data-testid="detail-pkid"]').textContent,
    ).toContain('1');
    expect(text).toContain('Alpha 課程');
    expect(text).toContain('Acme');
    expect(text).toContain('認證班');
    expect(text).toContain('MCSA');
    expect(text).toContain('IT 管理');
    expect(fixture.nativeElement.querySelectorAll('input').length).toBe(0);
  });

  it('navigates to the partner detail page', () => {
    component()['viewPartner'](10);
    expect(router.navigate).toHaveBeenCalledWith(['/partners', 10]);
  });

  it('navigates to the edit page', () => {
    fixture.nativeElement.querySelector('[data-testid="edit-button"] button').click();
    expect(router.navigate).toHaveBeenCalledWith(['/courses', '1', 'edit']);
  });

  it('returns to the list when the course does not exist', () => {
    service.getById.and.returnValue(throwError(() => new HttpErrorResponse({ status: 404 })));

    const missing = TestBed.createComponent(CourseDetail);
    missing.componentRef.setInput('id', '99');
    missing.detectChanges();

    expect(router.navigate).toHaveBeenCalledWith(['/courses']);
  });

  function component(): CourseDetail {
    return fixture.componentInstance;
  }
});
