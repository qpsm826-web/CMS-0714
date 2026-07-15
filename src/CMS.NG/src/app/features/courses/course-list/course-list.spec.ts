import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { Confirmation, ConfirmationService, MessageService } from 'primeng/api';

import { Course } from '@core/models/course.model';
import { CourseService } from '@core/services/course.service';
import { LookupService } from '@core/services/lookup.service';
import { CourseList } from './course-list';

describe('CourseList', () => {
  let fixture: ComponentFixture<CourseList>;
  let component: CourseList;
  let service: jasmine.SpyObj<CourseService>;
  let lookupService: jasmine.SpyObj<LookupService>;
  let router: jasmine.SpyObj<Router>;
  let confirmationService: ConfirmationService;
  let messageService: MessageService;

  const courses: Course[] = [
    {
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
    },
    {
      pkid: 2,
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
      partner: { pkid: 10, name: 'Acme' },
      courseGroup: null,
      publishStatus: { pkid: 2, description: '草稿' },
      certificationCount: 0,
      jobCategoryCount: 0,
      certifications: [],
      jobCategories: [],
    },
  ];

  beforeEach(async () => {
    sessionStorage.clear();

    service = jasmine.createSpyObj<CourseService>('CourseService', ['query', 'delete']);
    service.query.and.returnValue(of(courses));
    service.delete.and.returnValue(of(void 0));

    lookupService = jasmine.createSpyObj<LookupService>('LookupService', [
      'getPartners',
      'getCourseGroups',
      'getPublishStatuses',
    ]);
    lookupService.getPartners.and.returnValue(of([{ pkid: 10, name: 'Acme' }]));
    lookupService.getCourseGroups.and.returnValue(of([{ pkid: 20, description: '認證班' }]));
    lookupService.getPublishStatuses.and.returnValue(
      of([
        { pkid: 1, description: '已發布' },
        { pkid: 2, description: '草稿' },
      ]),
    );

    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [CourseList],
      providers: [
        provideNoopAnimations(),
        { provide: CourseService, useValue: service },
        { provide: LookupService, useValue: lookupService },
        { provide: Router, useValue: router },
        ConfirmationService,
        MessageService,
      ],
    }).compileComponents();

    confirmationService = TestBed.inject(ConfirmationService);
    messageService = TestBed.inject(MessageService);

    fixture = TestBed.createComponent(CourseList);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => sessionStorage.clear());

  it('loads courses on init and renders one row per course', () => {
    expect(service.query).toHaveBeenCalledTimes(1);

    const rows = fixture.nativeElement.querySelectorAll('tbody tr[data-testid^="course-row-"]');
    expect(rows.length).toBe(2);
    expect(fixture.nativeElement.textContent).toContain('Alpha 課程');
    expect(fixture.nativeElement.textContent).toContain('Beta 課程');
  });

  it('renders the partner name from the nav object, not the raw pkid', () => {
    expect(fixture.nativeElement.textContent).toContain('Acme');
  });

  it('applies the keyword filter, resets to page 1 and closes the drawer', () => {
    component['filters'].keyword = 'Alpha';
    component['filterVisible'].set(true);
    component['page'].set({ first: 20, rows: 20 });

    component['applyFilters']();

    expect(service.query).toHaveBeenCalledWith(jasmine.objectContaining({ keyword: 'Alpha' }));
    expect(component['page']().first).toBe(0);
    expect(component['filterVisible']()).toBeFalse();
  });

  it('persists filters, sort and page to session storage', () => {
    component['filters'].keyword = 'Alpha';
    component['applyFilters']();
    component['onSort']({ field: 'title', order: -1 });
    component['onPage']({ first: 20, rows: 50 });

    expect(JSON.parse(sessionStorage.getItem('course-list-filters')!).keyword).toBe('Alpha');
    expect(JSON.parse(sessionStorage.getItem('course-list-sort')!)).toEqual({
      field: 'title',
      order: -1,
    });
    expect(JSON.parse(sessionStorage.getItem('course-list-page')!)).toEqual({
      first: 20,
      rows: 50,
    });
  });

  it('clears the filters, including the date range pickers', () => {
    component['filters'].keyword = 'Alpha';
    component['scheduleOnFromDate'] = new Date(2026, 0, 1);
    component['applyFilters']();

    component['clearFilters']();

    expect(component['filters'].keyword).toBeNull();
    expect(component['scheduleOnFromDate']).toBeNull();
  });

  it('converts the date range pickers to ISO strings on apply', () => {
    component['scheduleOnFromDate'] = new Date(2026, 0, 15);
    component['scheduleOnToDate'] = new Date(2026, 5, 30);

    component['applyFilters']();

    expect(service.query).toHaveBeenCalledWith(
      jasmine.objectContaining({ scheduleOnFrom: '2026-01-15', scheduleOnTo: '2026-06-30' }),
    );
  });

  it('deletes a course after confirmation and reloads the list', () => {
    spyOn(confirmationService, 'confirm').and.callFake((c: Confirmation) => {
      c.accept?.();
      return confirmationService;
    });
    service.query.calls.reset();

    component['confirmDelete'](courses[0]);

    expect(service.delete).toHaveBeenCalledWith(1);
    expect(service.query).toHaveBeenCalledTimes(1);
  });

  it('surfaces the API message when a course in use cannot be deleted', () => {
    spyOn(confirmationService, 'confirm').and.callFake((c: Confirmation) => {
      c.accept?.();
      return confirmationService;
    });
    const toast = spyOn(messageService, 'add');
    service.delete.and.returnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 409,
            error: { detail: '此課程仍有 3 筆資料使用中，無法刪除。' },
          }),
      ),
    );

    component['confirmDelete'](courses[0]);

    expect(toast).toHaveBeenCalledWith(
      jasmine.objectContaining({
        severity: 'error',
        detail: '此課程仍有 3 筆資料使用中，無法刪除。',
      }),
    );
  });

  it('navigates to add, view and edit', () => {
    component['add']();
    expect(router.navigate).toHaveBeenCalledWith(['/courses/new']);

    component['view'](courses[0]);
    expect(router.navigate).toHaveBeenCalledWith(['/courses', 1]);

    component['edit'](courses[0]);
    expect(router.navigate).toHaveBeenCalledWith(['/courses', 1, 'edit']);
  });
});
