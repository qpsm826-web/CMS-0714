import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { RowAuditService } from '@core/services/row-audit.service';
import { MessageService } from 'primeng/api';

import { CourseGroup } from '@core/models/course-group.model';
import { CourseGroupService } from '@core/services/course-group.service';
import { CourseGroupForm } from './course-group-form';

describe('CourseGroupForm', () => {
  let service: jasmine.SpyObj<CourseGroupService>;
  let router: jasmine.SpyObj<Router>;
  let messageService: MessageService;

  const certification: CourseGroup = {
    pkid: 1,
    description: '認證班',
  };

  /** Creates the component; passing an id puts it in edit mode. */
  function create(id?: string): ComponentFixture<CourseGroupForm> {
    const fixture = TestBed.createComponent(CourseGroupForm);
    if (id) {
      fixture.componentRef.setInput('id', id);
    }
    fixture.detectChanges();
    return fixture;
  }

  beforeEach(async () => {
    service = jasmine.createSpyObj<CourseGroupService>('CourseGroupService', [
      'getById',
      'create',
      'update',
    ]);
    service.getById.and.returnValue(of(certification));
    service.create.and.returnValue(of(certification));
    service.update.and.returnValue(of(certification));

    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [CourseGroupForm],
      providers: [
        provideNoopAnimations(),
        { provide: RowAuditService, useValue: { getForRecord: () => of([]) } },
        { provide: CourseGroupService, useValue: service },
        { provide: Router, useValue: router },
        MessageService,
      ],
    }).compileComponents();

    messageService = TestBed.inject(MessageService);
  });

  describe('add mode', () => {
    let fixture: ComponentFixture<CourseGroupForm>;
    let component: CourseGroupForm;

    beforeEach(() => {
      fixture = create();
      component = fixture.componentInstance;
    });

    it('does not fetch a course group and has no pkid yet', () => {
      expect(service.getById).not.toHaveBeenCalled();
      expect(component['pkid']()).toBeNull();
      expect(fixture.nativeElement.textContent).toContain('新增課程群組');
    });

    it('renders no pkid input in add mode', () => {
      expect(fixture.nativeElement.querySelector('[data-testid="form-pkid"]')).toBeNull();
    });

    it('does not save an invalid form', () => {
      component['save']();

      expect(service.create).not.toHaveBeenCalled();
      expect(component['form'].controls.description.touched).toBeTrue();
    });

    it('creates the course group with pkid 0 and trimmed fields', () => {
      component['form'].patchValue({
        description: '  養成班  ',
      });

      component['save']();

      expect(service.create).toHaveBeenCalledWith({
        pkid: 0,
        description: '養成班',
      });
      expect(service.update).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/course-groups']);
    });

    it('surfaces an error from the API', () => {
      const toast = spyOn(messageService, 'add');
      service.create.and.returnValue(
        throwError(
          () => new HttpErrorResponse({ status: 500, error: { detail: '伺服器發生錯誤。' } })
        )
      );
      component['form'].patchValue({
        description: '養成班',
      });

      component['save']();

      expect(toast).toHaveBeenCalledWith(
        jasmine.objectContaining({ severity: 'error', detail: '伺服器發生錯誤。' })
      );
      expect(router.navigate).not.toHaveBeenCalled();
    });
  });

  describe('edit mode', () => {
    let fixture: ComponentFixture<CourseGroupForm>;
    let component: CourseGroupForm;

    beforeEach(() => {
      fixture = create('1');
      component = fixture.componentInstance;
    });

    it('loads the course group by pkid', () => {
      expect(service.getById).toHaveBeenCalledWith(1);
    });

    it('patches the form and stores the pkid outside the form', () => {
      expect(component['form'].getRawValue()).toEqual({
        description: '認證班',
      });
      expect(component['pkid']()).toBe(1);
      expect(fixture.nativeElement.textContent).toContain('編輯課程群組');
    });

    it('displays the pkid as a read-only label, not a form input', () => {
      const pkidEl = fixture.nativeElement.querySelector('[data-testid="form-pkid"]');
      expect(pkidEl.textContent).toContain('1');
      expect(pkidEl.tagName).not.toBe('INPUT');
    });

    it('updates with the loaded pkid spliced into the payload', () => {
      component['form'].patchValue({ description: '認證班（修改）' });

      component['save']();

      expect(service.update).toHaveBeenCalledWith({
        pkid: 1,
        description: '認證班（修改）',
      });
      expect(service.create).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/course-groups']);
    });

    it('cancels back to the list without saving', () => {
      component['cancel']();

      expect(service.update).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/course-groups']);
    });
  });
});
