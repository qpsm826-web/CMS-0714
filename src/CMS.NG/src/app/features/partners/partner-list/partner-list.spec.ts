import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { Confirmation, ConfirmationService, MessageService } from 'primeng/api';

import { Partner } from '@core/models/partner.model';
import { PartnerService } from '@core/services/partner.service';
import { PartnerList } from './partner-list';

describe('PartnerList', () => {
  let fixture: ComponentFixture<PartnerList>;
  let component: PartnerList;
  let service: jasmine.SpyObj<PartnerService>;
  let router: jasmine.SpyObj<Router>;
  let confirmationService: ConfirmationService;
  let messageService: MessageService;

  const partners: Partner[] = [
    {
      pkid: 1,
      name: 'Acme',
      appKey: 'ACME',
      nameOnPartnerMenu: 'Acme 合作夥伴',
      nameOnCourseDetailPage: 'Acme',
      displayOrder: 1,
      imageFilename: 'acme.png',
    },
    {
      pkid: 2,
      name: 'Globex',
      appKey: 'GLBX',
      nameOnPartnerMenu: 'Globex 合作夥伴',
      nameOnCourseDetailPage: 'Globex',
      displayOrder: 2,
      imageFilename: null,
    },
  ];

  beforeEach(async () => {
    sessionStorage.clear();

    service = jasmine.createSpyObj<PartnerService>('PartnerService', ['query', 'delete']);
    service.query.and.returnValue(of(partners));
    service.delete.and.returnValue(of(void 0));

    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [PartnerList],
      providers: [
        provideNoopAnimations(),
        { provide: PartnerService, useValue: service },
        { provide: Router, useValue: router },
        ConfirmationService,
        MessageService,
      ],
    }).compileComponents();

    confirmationService = TestBed.inject(ConfirmationService);
    messageService = TestBed.inject(MessageService);

    fixture = TestBed.createComponent(PartnerList);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => sessionStorage.clear());

  it('loads partners on init and renders one row per partner', () => {
    expect(service.query).toHaveBeenCalledTimes(1);

    const rows = fixture.nativeElement.querySelectorAll('tbody tr[data-testid^="partner-row-"]');
    expect(rows.length).toBe(2);
    expect(fixture.nativeElement.textContent).toContain('Acme');
    expect(fixture.nativeElement.textContent).toContain('Globex');
  });

  it('applies the keyword filter, resets to page 1 and closes the drawer', () => {
    component['filters'].keyword = 'Acme';
    component['filterVisible'].set(true);
    component['page'].set({ first: 20, rows: 20 });

    component['applyFilters']();

    expect(service.query).toHaveBeenCalledWith(jasmine.objectContaining({ keyword: 'Acme' }));
    expect(component['page']().first).toBe(0);
    expect(component['filterVisible']()).toBeFalse();
  });

  it('persists filters, sort and page to session storage', () => {
    component['filters'].keyword = 'Acme';
    component['applyFilters']();
    component['onSort']({ field: 'name', order: -1 });
    component['onPage']({ first: 20, rows: 50 });

    expect(JSON.parse(sessionStorage.getItem('partner-list-filters')!).keyword).toBe('Acme');
    expect(JSON.parse(sessionStorage.getItem('partner-list-sort')!)).toEqual({
      field: 'name',
      order: -1,
    });
    expect(JSON.parse(sessionStorage.getItem('partner-list-page')!)).toEqual({
      first: 20,
      rows: 50,
    });
  });

  it('restores persisted filters when the component is recreated', () => {
    sessionStorage.setItem('partner-list-filters', JSON.stringify({ keyword: 'Globex' }));

    const restored = TestBed.createComponent(PartnerList);
    restored.detectChanges();

    expect(service.query).toHaveBeenCalledWith(jasmine.objectContaining({ keyword: 'Globex' }));
  });

  it('clears the filters', () => {
    component['filters'].keyword = 'Acme';
    component['applyFilters']();

    component['clearFilters']();

    expect(component['filters']).toEqual({ keyword: null });
  });

  it('deletes a partner after confirmation and reloads the list', () => {
    spyOn(confirmationService, 'confirm').and.callFake((c: Confirmation) => {
      c.accept?.();
      return confirmationService;
    });
    service.query.calls.reset();

    component['confirmDelete'](partners[0]);

    expect(service.delete).toHaveBeenCalledWith(1);
    expect(service.query).toHaveBeenCalledTimes(1);
  });

  it('surfaces the API message when a partner in use cannot be deleted', () => {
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
            error: { detail: '此合作廠商仍有 5 筆資料使用中，無法刪除。' },
          })
      )
    );

    component['confirmDelete'](partners[0]);

    expect(toast).toHaveBeenCalledWith(
      jasmine.objectContaining({
        severity: 'error',
        detail: '此合作廠商仍有 5 筆資料使用中，無法刪除。',
      })
    );
  });

  it('navigates to add, view and edit', () => {
    component['add']();
    expect(router.navigate).toHaveBeenCalledWith(['/partners/new']);

    component['view'](partners[0]);
    expect(router.navigate).toHaveBeenCalledWith(['/partners', 1]);

    component['edit'](partners[0]);
    expect(router.navigate).toHaveBeenCalledWith(['/partners', 1, 'edit']);
  });
});
