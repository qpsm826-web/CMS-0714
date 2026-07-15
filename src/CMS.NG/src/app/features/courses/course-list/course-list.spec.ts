import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { Confirmation, ConfirmationService, MessageService } from 'primeng/api';

import { Course, CourseRequest } from '@core/models/course.model';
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

  /** getById returns the full record (list rows omit the n-n lists the update must preserve). */
  function fullCourse(pkid: number): Course {
    const base = courses.find((c) => c.pkid === pkid)!;
    return {
      ...base,
      certifications: [{ pkid: 5, title: 'MCSA', partnerPkid: 10 }],
      jobCategories: [{ pkid: 7, description: 'IT 管理' }],
    };
  }

  beforeEach(async () => {
    sessionStorage.clear();

    service = jasmine.createSpyObj<CourseService>('CourseService', [
      'query',
      'delete',
      'getById',
      'update',
    ]);
    service.query.and.returnValue(of(courses));
    service.delete.and.returnValue(of(void 0));
    service.getById.and.callFake((pkid: number) => of(fullCourse(pkid)));
    service.update.and.callFake((request: CourseRequest) => {
      const base = courses.find((c) => c.pkid === request.pkid)!;
      return of({ ...base, ...request } as unknown as Course);
    });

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

  describe('inline editing', () => {
    it('enters edit mode on double-click but not on single click', () => {
      const cell = fixture.nativeElement.querySelector('[data-testid="cell-title-1"]');

      cell.dispatchEvent(new MouseEvent('click', { bubbles: true }));
      fixture.detectChanges();
      expect(component['editing']()).toBeNull();
      expect(cell.querySelector('[data-testid="cell-editor"]')).toBeNull();

      cell.dispatchEvent(new MouseEvent('dblclick', { bubbles: true }));
      fixture.detectChanges();
      expect(component['isEditing'](courses[0], 'title')).toBeTrue();
      expect(cell.querySelector('[data-testid="cell-editor"]')).not.toBeNull();
    });

    it('does not make the read-only pkid, partner and course-group columns editable', () => {
      for (const testid of ['cell-pkid-1', 'cell-partner-1', 'cell-group-1']) {
        const cell = fixture.nativeElement.querySelector(`[data-testid="${testid}"]`);
        cell.dispatchEvent(new MouseEvent('dblclick', { bubbles: true }));
        fixture.detectChanges();
      }
      expect(component['editing']()).toBeNull();
    });

    it('persists an edited cell through getById + update on blur, preserving the n-n links', fakeAsync(() => {
      component['startEdit'](courses[0], 'title');
      component['editValue'] = 'Alpha 課程（修訂）';
      component['commit'](courses[0], 'title');
      tick();

      expect(service.getById).toHaveBeenCalledWith(1);
      expect(service.update).toHaveBeenCalledWith(
        jasmine.objectContaining({
          pkid: 1,
          title: 'Alpha 課程（修訂）',
          certificationPkids: [5],
          jobCategoryPkids: [7],
        }),
      );
      expect(component['editing']()).toBeNull();
      expect(component['courses']().find((c) => c.pkid === 1)!.title).toBe('Alpha 課程（修訂）');
    }));

    it('maps the date and dropdown editors to the right request fields', fakeAsync(() => {
      component['startEdit'](courses[0], 'scheduleOn');
      component['editValue'] = new Date(2027, 5, 15);
      component['commit'](courses[0], 'scheduleOn');
      tick();
      expect(service.update).toHaveBeenCalledWith(
        jasmine.objectContaining({ scheduleOn: '2027-06-15' }),
      );

      component['startEdit'](courses[0], 'publishStatusPkid');
      component['editValue'] = 2;
      component['commit'](courses[0], 'publishStatusPkid');
      tick();
      expect(service.update).toHaveBeenCalledWith(
        jasmine.objectContaining({ publishStatusPkid: 2 }),
      );
    }));

    it('blocks an empty required field, keeps edit mode and does not save', () => {
      component['startEdit'](courses[0], 'title');
      component['editValue'] = '   ';
      component['commit'](courses[0], 'title');

      expect(component['editError']()).toBeTruthy();
      expect(component['isEditing'](courses[0], 'title')).toBeTrue();
      expect(service.update).not.toHaveBeenCalled();
    });

    it('rejects negative values in 時數 / 定價 / 點數', () => {
      for (const field of ['hour', 'listPrice', 'learningCredit'] as const) {
        component['startEdit'](courses[0], field);
        component['editValue'] = -1;
        component['commit'](courses[0], field);
        expect(component['editError']()).toBeTruthy();
      }
      expect(service.update).not.toHaveBeenCalled();
    });

    it('rejects a non-numeric value in a numeric column', () => {
      component['startEdit'](courses[0], 'hour');
      component['editValue'] = null;
      component['commit'](courses[0], 'hour');

      expect(component['editError']()).toBeTruthy();
      expect(service.update).not.toHaveBeenCalled();
    });

    it('rejects an invalid date', () => {
      component['startEdit'](courses[0], 'scheduleOn');
      component['editValue'] = new Date('not-a-date');
      component['commit'](courses[0], 'scheduleOn');

      expect(component['editError']()).toBeTruthy();
      expect(service.update).not.toHaveBeenCalled();
    });

    it('rejects 上架日期 later than 下架日期', () => {
      // courses[0].scheduleOff is 2036-01-01.
      component['startEdit'](courses[0], 'scheduleOn');
      component['editValue'] = new Date(2037, 0, 1);
      component['commit'](courses[0], 'scheduleOn');

      expect(component['editError']()).toBeTruthy();
      expect(service.update).not.toHaveBeenCalled();
    });

    it('reverts the cell and surfaces the error when the server rejects the save', fakeAsync(() => {
      const toast = spyOn(messageService, 'add');
      service.update.and.returnValue(
        throwError(() => new HttpErrorResponse({ status: 500, error: { detail: '伺服器錯誤' } })),
      );

      component['startEdit'](courses[0], 'title');
      component['editValue'] = '不會保存';
      component['commit'](courses[0], 'title');
      tick();

      expect(component['editing']()).toBeNull();
      expect(component['courses']().find((c) => c.pkid === 1)!.title).toBe('Alpha 課程');
      expect(toast).toHaveBeenCalledWith(
        jasmine.objectContaining({ severity: 'error', detail: '伺服器錯誤' }),
      );
    }));
  });
});
