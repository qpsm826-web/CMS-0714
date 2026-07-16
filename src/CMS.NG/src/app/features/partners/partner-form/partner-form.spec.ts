import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { RowAuditService } from '@core/services/row-audit.service';
import { MessageService } from 'primeng/api';

import { Partner } from '@core/models/partner.model';
import { PartnerService } from '@core/services/partner.service';
import { PartnerForm } from './partner-form';

describe('PartnerForm', () => {
  let service: jasmine.SpyObj<PartnerService>;
  let router: jasmine.SpyObj<Router>;
  let messageService: MessageService;

  const acme: Partner = {
    pkid: 1,
    name: 'Acme',
    appKey: 'ACME',
    nameOnPartnerMenu: 'Acme 合作夥伴',
    nameOnCourseDetailPage: 'Acme',
    displayOrder: 1,
    imageFilename: 'acme.png',
  };

  /** Creates the component; passing an id puts it in edit mode. */
  function create(id?: string): ComponentFixture<PartnerForm> {
    const fixture = TestBed.createComponent(PartnerForm);
    if (id) {
      fixture.componentRef.setInput('id', id);
    }
    fixture.detectChanges();
    return fixture;
  }

  beforeEach(async () => {
    service = jasmine.createSpyObj<PartnerService>('PartnerService', [
      'getById',
      'create',
      'update',
    ]);
    service.getById.and.returnValue(of(acme));
    service.create.and.returnValue(of(acme));
    service.update.and.returnValue(of(acme));

    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [PartnerForm],
      providers: [
        provideNoopAnimations(),
        { provide: RowAuditService, useValue: { getForRecord: () => of([]) } },
        { provide: PartnerService, useValue: service },
        { provide: Router, useValue: router },
        MessageService,
      ],
    }).compileComponents();

    messageService = TestBed.inject(MessageService);
  });

  describe('add mode', () => {
    let fixture: ComponentFixture<PartnerForm>;
    let component: PartnerForm;

    beforeEach(() => {
      fixture = create();
      component = fixture.componentInstance;
    });

    it('does not fetch a partner and has no pkid yet', () => {
      expect(service.getById).not.toHaveBeenCalled();
      expect(component['pkid']()).toBeNull();
      expect(fixture.nativeElement.textContent).toContain('新增合作廠商');
    });

    it('renders no pkid input in add mode', () => {
      expect(fixture.nativeElement.querySelector('[data-testid="form-pkid"]')).toBeNull();
    });

    it('does not save an invalid form', () => {
      component['save']();

      expect(service.create).not.toHaveBeenCalled();
      expect(component['form'].controls.name.touched).toBeTrue();
    });

    it('creates the partner with pkid 0 and trimmed fields', () => {
      component['form'].patchValue({
        name: '  Globex  ',
        appKey: 'GLBX',
        nameOnPartnerMenu: '  Globex 合作夥伴  ',
        nameOnCourseDetailPage: 'Globex',
        displayOrder: 2,
        imageFilename: '  ',
      });

      component['save']();

      expect(service.create).toHaveBeenCalledWith({
        pkid: 0,
        name: 'Globex',
        appKey: 'GLBX',
        nameOnPartnerMenu: 'Globex 合作夥伴',
        nameOnCourseDetailPage: 'Globex',
        displayOrder: 2,
        imageFilename: null,
      });
      expect(service.update).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/partners']);
    });

    it('surfaces an error from the API', () => {
      const toast = spyOn(messageService, 'add');
      service.create.and.returnValue(
        throwError(
          () => new HttpErrorResponse({ status: 500, error: { detail: '伺服器發生錯誤。' } })
        )
      );
      component['form'].patchValue({
        name: 'Globex',
        appKey: 'GLBX',
        nameOnPartnerMenu: 'Globex',
        nameOnCourseDetailPage: 'Globex',
        displayOrder: 1,
      });

      component['save']();

      expect(toast).toHaveBeenCalledWith(
        jasmine.objectContaining({ severity: 'error', detail: '伺服器發生錯誤。' })
      );
      expect(router.navigate).not.toHaveBeenCalled();
    });
  });

  describe('edit mode', () => {
    let fixture: ComponentFixture<PartnerForm>;
    let component: PartnerForm;

    beforeEach(() => {
      fixture = create('1');
      component = fixture.componentInstance;
    });

    it('loads the partner by pkid', () => {
      expect(service.getById).toHaveBeenCalledWith(1);
    });

    it('patches the form and stores the pkid outside the form', () => {
      expect(component['form'].getRawValue()).toEqual({
        name: 'Acme',
        appKey: 'ACME',
        nameOnPartnerMenu: 'Acme 合作夥伴',
        nameOnCourseDetailPage: 'Acme',
        displayOrder: 1,
        imageFilename: 'acme.png',
      });
      expect(component['pkid']()).toBe(1);
      expect(fixture.nativeElement.textContent).toContain('編輯合作廠商');
    });

    it('displays the pkid as a read-only label, not a form input', () => {
      const pkidEl = fixture.nativeElement.querySelector('[data-testid="form-pkid"]');
      expect(pkidEl.textContent).toContain('1');
      expect(pkidEl.tagName).not.toBe('INPUT');
    });

    it('updates with the loaded pkid spliced into the payload', () => {
      component['form'].patchValue({ name: 'Acme（修改）' });

      component['save']();

      expect(service.update).toHaveBeenCalledWith({
        pkid: 1,
        name: 'Acme（修改）',
        appKey: 'ACME',
        nameOnPartnerMenu: 'Acme 合作夥伴',
        nameOnCourseDetailPage: 'Acme',
        displayOrder: 1,
        imageFilename: 'acme.png',
      });
      expect(service.create).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/partners']);
    });

    it('cancels back to the list without saving', () => {
      component['cancel']();

      expect(service.update).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/partners']);
    });
  });
});
