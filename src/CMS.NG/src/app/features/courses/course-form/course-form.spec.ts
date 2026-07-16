import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { RowAuditService } from '@core/services/row-audit.service';
import { MessageService } from 'primeng/api';

import { Course } from '@core/models/course.model';
import { CourseService } from '@core/services/course.service';
import { LookupService } from '@core/services/lookup.service';
import { CourseForm } from './course-form';

describe('CourseForm', () => {
  let service: jasmine.SpyObj<CourseService>;
  let lookupService: jasmine.SpyObj<LookupService>;
  let router: jasmine.SpyObj<Router>;
  let messageService: MessageService;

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
    jobCategoryCount: 0,
    certifications: [{ pkid: 1, title: 'MCSA', partnerPkid: 10 }],
    jobCategories: [],
  };

  /** Creates the component; passing an id puts it in edit mode. */
  function create(id?: string): ComponentFixture<CourseForm> {
    const fixture = TestBed.createComponent(CourseForm);
    if (id) {
      fixture.componentRef.setInput('id', id);
    }
    fixture.detectChanges();
    return fixture;
  }

  /** Minimal set of required-field values for a valid new course. */
  function validPatch() {
    return {
      title: 'Beta 課程',
      courseId: 'C002',
      prodCourseId: 'P002',
      friendlyUrl: 'beta-course',
      displayOrder: 2,
      partnerPkid: 10,
      publishStatusPkid: 2,
      scheduleOn: new Date(2026, 1, 1),
      scheduleOff: new Date(2036, 1, 1),
      hour: 16,
      listPrice: 20000,
      learningCredit: 2,
    };
  }

  /** Asserts the action toolbar is pinned (sticky, top 0) and still holds Save + Cancel. */
  function expectStickyToolbar(fixture: ComponentFixture<CourseForm>): void {
    const toolbar: HTMLElement = fixture.nativeElement.querySelector(
      '[data-testid="form-toolbar"]',
    );
    expect(toolbar).withContext('toolbar element').not.toBeNull();
    expect(toolbar.classList).toContain('form-toolbar');

    // The fixture host is attached to document.body in tests, so the scoped styles resolve.
    const style = getComputedStyle(toolbar);
    expect(style.position).withContext('toolbar position').toBe('sticky');
    expect(style.top).withContext('toolbar top offset').toBe('0px');

    expect(toolbar.querySelector('[data-testid="save-button"]'))
      .withContext('Save button')
      .not.toBeNull();
    expect(toolbar.querySelector('[data-testid="cancel-button"]'))
      .withContext('Cancel button')
      .not.toBeNull();
  }

  beforeEach(async () => {
    service = jasmine.createSpyObj<CourseService>('CourseService', ['getById', 'create', 'update']);
    service.getById.and.returnValue(of(alpha));
    service.create.and.returnValue(of(alpha));
    service.update.and.returnValue(of(alpha));

    lookupService = jasmine.createSpyObj<LookupService>('LookupService', [
      'getPartners',
      'getCourseGroups',
      'getPublishStatuses',
      'getCertifications',
      'getJobCategories',
    ]);
    lookupService.getPartners.and.returnValue(of([{ pkid: 10, name: 'Acme' }]));
    lookupService.getCourseGroups.and.returnValue(of([{ pkid: 20, description: '認證班' }]));
    lookupService.getPublishStatuses.and.returnValue(
      of([
        { pkid: 1, description: '已發布' },
        { pkid: 2, description: '草稿' },
      ]),
    );
    lookupService.getCertifications.and.returnValue(
      of([{ pkid: 1, title: 'MCSA', partnerPkid: 10 }]),
    );
    lookupService.getJobCategories.and.returnValue(of([{ pkid: 1, description: 'IT 管理' }]));

    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [CourseForm],
      providers: [
        provideNoopAnimations(),
        { provide: RowAuditService, useValue: { getForRecord: () => of([]) } },
        { provide: CourseService, useValue: service },
        { provide: LookupService, useValue: lookupService },
        { provide: Router, useValue: router },
        MessageService,
      ],
    }).compileComponents();

    messageService = TestBed.inject(MessageService);
  });

  describe('add mode', () => {
    let fixture: ComponentFixture<CourseForm>;
    let component: CourseForm;

    beforeEach(() => {
      fixture = create();
      component = fixture.componentInstance;
    });

    it('loads all lookups and does not fetch a course', () => {
      expect(lookupService.getPartners).toHaveBeenCalled();
      expect(lookupService.getCourseGroups).toHaveBeenCalled();
      expect(lookupService.getPublishStatuses).toHaveBeenCalled();
      expect(lookupService.getCertifications).toHaveBeenCalled();
      expect(lookupService.getJobCategories).toHaveBeenCalled();
      expect(service.getById).not.toHaveBeenCalled();
      expect(component['pkid']()).toBeNull();
      expect(fixture.nativeElement.textContent).toContain('新增課程');
    });

    it('renders no pkid label in add mode', () => {
      expect(fixture.nativeElement.querySelector('[data-testid="form-pkid"]')).toBeNull();
    });

    it('pins the action toolbar (sticky) with Save and Cancel present', () => {
      expectStickyToolbar(fixture);
    });

    it('does not save an invalid form', () => {
      component['save']();

      expect(service.create).not.toHaveBeenCalled();
      expect(component['form'].controls.title.touched).toBeTrue();
    });

    it('creates the course with pkid 0, trimmed fields and ISO dates', () => {
      component['form'].patchValue(validPatch());

      component['save']();

      expect(service.create).toHaveBeenCalledWith(
        jasmine.objectContaining({
          pkid: 0,
          title: 'Beta 課程',
          courseId: 'C002',
          scheduleOn: '2026-02-01',
          scheduleOff: '2036-02-01',
          courseGroupPkid: null,
          certificationPkids: [],
          jobCategoryPkids: [],
        }),
      );
      expect(service.update).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/courses']);
    });

    it('includes selected certifications and job categories in the payload', () => {
      component['form'].patchValue({
        ...validPatch(),
        certificationPkids: [1],
        jobCategoryPkids: [1],
      });

      component['save']();

      expect(service.create).toHaveBeenCalledWith(
        jasmine.objectContaining({ certificationPkids: [1], jobCategoryPkids: [1] }),
      );
    });

    it('surfaces an error from the API', () => {
      const toast = spyOn(messageService, 'add');
      service.create.and.returnValue(
        throwError(
          () => new HttpErrorResponse({ status: 500, error: { detail: '伺服器發生錯誤。' } }),
        ),
      );
      component['form'].patchValue(validPatch());

      component['save']();

      expect(toast).toHaveBeenCalledWith(
        jasmine.objectContaining({ severity: 'error', detail: '伺服器發生錯誤。' }),
      );
      expect(router.navigate).not.toHaveBeenCalled();
    });
  });

  describe('edit mode', () => {
    let fixture: ComponentFixture<CourseForm>;
    let component: CourseForm;

    beforeEach(() => {
      fixture = create('1');
      component = fixture.componentInstance;
    });

    it('loads the course by pkid alongside the lookups', () => {
      expect(service.getById).toHaveBeenCalledWith(1);
      expect(lookupService.getPartners).toHaveBeenCalled();
    });

    it('patches the form, converting ISO date strings to Date objects', () => {
      const value = component['form'].getRawValue();
      expect(value.title).toBe('Alpha 課程');
      expect(value.courseGroupPkid).toBe(20);
      expect(value.certificationPkids).toEqual([1]);
      expect(value.scheduleOn).toEqual(new Date(2026, 0, 1));
      expect(value.scheduleOff).toEqual(new Date(2036, 0, 1));
      expect(component['pkid']()).toBe(1);
      expect(fixture.nativeElement.textContent).toContain('編輯課程');
    });

    it('displays the pkid as a read-only label, not a form input', () => {
      const pkidEl = fixture.nativeElement.querySelector('[data-testid="form-pkid"]');
      expect(pkidEl.textContent).toContain('1');
      expect(pkidEl.tagName).not.toBe('INPUT');
    });

    it('pins the action toolbar (sticky) with Save and Cancel present', () => {
      expectStickyToolbar(fixture);
    });

    it('updates with the loaded pkid spliced into the payload', () => {
      component['form'].patchValue({ title: 'Alpha 課程（修改）' });

      component['save']();

      expect(service.update).toHaveBeenCalledWith(
        jasmine.objectContaining({ pkid: 1, title: 'Alpha 課程（修改）' }),
      );
      expect(service.create).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/courses']);
    });

    it('cancels back to the list without saving', () => {
      component['cancel']();

      expect(service.update).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/courses']);
    });
  });
});
