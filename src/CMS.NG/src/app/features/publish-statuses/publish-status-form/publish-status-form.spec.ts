import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { RowAuditService } from '@core/services/row-audit.service';
import { MessageService } from 'primeng/api';

import { PublishStatus } from '@core/models/publish-status.model';
import { PublishStatusService } from '@core/services/publish-status.service';
import { PublishStatusForm } from './publish-status-form';

describe('PublishStatusForm', () => {
  let service: jasmine.SpyObj<PublishStatusService>;
  let router: jasmine.SpyObj<Router>;
  let messageService: MessageService;

  const draft: PublishStatus = {
    pkid: 1,
    description: '草稿',
    isDraft: true,
    isPublished: false,
    isDiscontinued: false,
  };

  /** Creates the component; passing an id puts it in edit mode. */
  function create(id?: string): ComponentFixture<PublishStatusForm> {
    const fixture = TestBed.createComponent(PublishStatusForm);
    if (id) {
      fixture.componentRef.setInput('id', id);
    }
    fixture.detectChanges();
    return fixture;
  }

  beforeEach(async () => {
    service = jasmine.createSpyObj<PublishStatusService>('PublishStatusService', [
      'getById',
      'create',
      'update',
    ]);
    service.getById.and.returnValue(of(draft));
    service.create.and.returnValue(of(draft));
    service.update.and.returnValue(of(draft));

    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [PublishStatusForm],
      providers: [
        provideNoopAnimations(),
        { provide: RowAuditService, useValue: { getForRecord: () => of([]) } },
        { provide: PublishStatusService, useValue: service },
        { provide: Router, useValue: router },
        MessageService,
      ],
    }).compileComponents();

    messageService = TestBed.inject(MessageService);
  });

  describe('add mode', () => {
    let fixture: ComponentFixture<PublishStatusForm>;
    let component: PublishStatusForm;

    beforeEach(() => {
      fixture = create();
      component = fixture.componentInstance;
    });

    it('does not fetch a status and leaves pkid editable', () => {
      expect(service.getById).not.toHaveBeenCalled();
      expect(component['form'].controls.pkid.enabled).toBeTrue();
      expect(fixture.nativeElement.textContent).toContain('新增發布狀態');
    });

    it('does not save an invalid form', () => {
      component['save']();

      expect(service.create).not.toHaveBeenCalled();
      expect(component['form'].controls.description.touched).toBeTrue();
    });

    it('creates the status with the client-supplied pkid and trimmed description', () => {
      component['form'].patchValue({
        pkid: 3,
        description: '  已停用  ',
        isDiscontinued: true,
      });

      component['save']();

      expect(service.create).toHaveBeenCalledWith({
        pkid: 3,
        description: '已停用',
        isDraft: false,
        isPublished: false,
        isDiscontinued: true,
      });
      expect(service.update).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/publish-statuses']);
    });

    it('surfaces a duplicate-pkid conflict from the API', () => {
      const toast = spyOn(messageService, 'add');
      service.create.and.returnValue(
        throwError(
          () =>
            new HttpErrorResponse({
              status: 409,
              error: { detail: "發布狀態代碼 '1' 已存在。" },
            })
        )
      );
      component['form'].patchValue({ pkid: 1, description: '草稿' });

      component['save']();

      expect(toast).toHaveBeenCalledWith(
        jasmine.objectContaining({ severity: 'error', detail: "發布狀態代碼 '1' 已存在。" })
      );
      expect(router.navigate).not.toHaveBeenCalled();
    });
  });

  describe('edit mode', () => {
    let fixture: ComponentFixture<PublishStatusForm>;
    let component: PublishStatusForm;

    beforeEach(() => {
      fixture = create('1');
      component = fixture.componentInstance;
    });

    it('loads the status by pkid', () => {
      expect(service.getById).toHaveBeenCalledWith(1);
    });

    it('patches the form', () => {
      expect(component['form'].getRawValue()).toEqual({
        pkid: 1,
        description: '草稿',
        isDraft: true,
        isPublished: false,
        isDiscontinued: false,
      });
    });

    it('disables pkid because it is the primary key', () => {
      expect(component['form'].controls.pkid.disabled).toBeTrue();
      expect(fixture.nativeElement.textContent).toContain('編輯發布狀態');
    });

    it('updates with the disabled pkid still in the payload', () => {
      component['form'].patchValue({ description: '草稿（修改）' });

      component['save']();

      expect(service.update).toHaveBeenCalledWith({
        pkid: 1,
        description: '草稿（修改）',
        isDraft: true,
        isPublished: false,
        isDiscontinued: false,
      });
      expect(service.create).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/publish-statuses']);
    });

    it('cancels back to the list without saving', () => {
      component['cancel']();

      expect(service.update).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/publish-statuses']);
    });
  });
});
