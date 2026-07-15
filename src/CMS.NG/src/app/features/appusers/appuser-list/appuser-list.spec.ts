import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { Confirmation, ConfirmationService, MessageService } from 'primeng/api';

import { AppUser } from '@core/models/app-user.model';
import { AppUserService } from '@core/services/app-user.service';
import { AppUserList } from './appuser-list';

describe('AppUserList', () => {
  let fixture: ComponentFixture<AppUserList>;
  let component: AppUserList;
  let service: jasmine.SpyObj<AppUserService>;
  let router: jasmine.SpyObj<Router>;
  let confirmationService: ConfirmationService;
  let messageService: MessageService;

  const users: AppUser[] = [
    {
      pkid: 1,
      userId: 'helen',
      userName: 'Helen Chen',
      isActive: true,
      passwordUpdatedTime: null,
      roleCount: 2,
      roles: [],
    },
    {
      pkid: 2,
      userId: 'miles@uuu.com.tw',
      userName: 'Miles Sun',
      isActive: false,
      passwordUpdatedTime: null,
      roleCount: 0,
      roles: [],
    },
  ];

  beforeEach(async () => {
    sessionStorage.clear();

    service = jasmine.createSpyObj<AppUserService>('AppUserService', ['query', 'delete']);
    service.query.and.returnValue(of(users));
    service.delete.and.returnValue(of(void 0));

    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [AppUserList],
      providers: [
        provideNoopAnimations(),
        { provide: AppUserService, useValue: service },
        { provide: Router, useValue: router },
        ConfirmationService,
        MessageService,
      ],
    }).compileComponents();

    confirmationService = TestBed.inject(ConfirmationService);
    messageService = TestBed.inject(MessageService);

    fixture = TestBed.createComponent(AppUserList);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => sessionStorage.clear());

  it('loads users on init and renders one row per user', () => {
    expect(service.query).toHaveBeenCalledTimes(1);

    const rows = fixture.nativeElement.querySelectorAll('tbody tr[data-testid^="user-row-"]');
    expect(rows.length).toBe(2);
    expect(fixture.nativeElement.textContent).toContain('Helen Chen');
    expect(fixture.nativeElement.textContent).toContain('Miles Sun');
  });

  it('shows the n-n role count column', () => {
    const firstRow = fixture.nativeElement.querySelector('[data-testid="user-row-helen"]');
    expect(firstRow.textContent).toContain('2');
  });

  it('applies the keyword filter, resets to page 1 and closes the drawer', () => {
    component['filters'].keyword = 'helen';
    component['filterVisible'].set(true);
    component['page'].set({ first: 20, rows: 20 });

    component['applyFilters']();

    expect(service.query).toHaveBeenCalledWith(jasmine.objectContaining({ keyword: 'helen' }));
    expect(component['page']().first).toBe(0);
    expect(component['filterVisible']()).toBeFalse();
  });

  it('filters by the active flag', () => {
    component['filters'].isActive = false;

    component['applyFilters']();

    expect(service.query).toHaveBeenCalledWith(jasmine.objectContaining({ isActive: false }));
  });

  it('persists filters, sort and page to session storage', () => {
    component['filters'].keyword = 'helen';
    component['applyFilters']();
    component['onSort']({ field: 'userName', order: -1 });
    component['onPage']({ first: 20, rows: 50 });

    expect(JSON.parse(sessionStorage.getItem('appuser-list-filters')!).keyword).toBe('helen');
    expect(JSON.parse(sessionStorage.getItem('appuser-list-sort')!)).toEqual({
      field: 'userName',
      order: -1,
    });
    expect(JSON.parse(sessionStorage.getItem('appuser-list-page')!)).toEqual({
      first: 20,
      rows: 50,
    });
  });

  it('restores persisted filters when the component is recreated', () => {
    sessionStorage.setItem('appuser-list-filters', JSON.stringify({ keyword: 'miles' }));

    const restored = TestBed.createComponent(AppUserList);
    restored.detectChanges();

    expect(service.query).toHaveBeenCalledWith(jasmine.objectContaining({ keyword: 'miles' }));
  });

  it('clears the filters', () => {
    component['filters'].keyword = 'helen';
    component['applyFilters']();

    component['clearFilters']();

    expect(component['filters']).toEqual({ keyword: null, isActive: null });
    expect(service.query).toHaveBeenCalledWith({ keyword: null, isActive: null });
  });

  it('deletes a user after confirmation and reloads the list', () => {
    spyOn(confirmationService, 'confirm').and.callFake((c: Confirmation) => {
      c.accept?.();
      return confirmationService;
    });
    service.query.calls.reset();

    component['confirmDelete'](users[0]);

    expect(service.delete).toHaveBeenCalledWith('helen');
    expect(service.query).toHaveBeenCalledTimes(1);
  });

  it('surfaces the API message when a delete fails', () => {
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
            error: { detail: '無法刪除此使用者。' },
          }),
      ),
    );

    component['confirmDelete'](users[0]);

    expect(toast).toHaveBeenCalledWith(
      jasmine.objectContaining({ severity: 'error', detail: '無法刪除此使用者。' }),
    );
  });

  it('navigates to add, view and edit', () => {
    component['add']();
    expect(router.navigate).toHaveBeenCalledWith(['/appusers/new']);

    component['view'](users[0]);
    expect(router.navigate).toHaveBeenCalledWith(['/appusers', 'helen']);

    component['edit'](users[0]);
    expect(router.navigate).toHaveBeenCalledWith(['/appusers', 'helen', 'edit']);
  });
});
