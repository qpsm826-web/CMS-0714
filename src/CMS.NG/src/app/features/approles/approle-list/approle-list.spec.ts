import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { Confirmation, ConfirmationService, MessageService } from 'primeng/api';

import { AppRole } from '@core/models/app-role.model';
import { AppRoleService } from '@core/services/app-role.service';
import { AppRoleList } from './approle-list';

describe('AppRoleList', () => {
  let fixture: ComponentFixture<AppRoleList>;
  let component: AppRoleList;
  let service: jasmine.SpyObj<AppRoleService>;
  let router: jasmine.SpyObj<Router>;
  let confirmationService: ConfirmationService;
  let messageService: MessageService;

  const roles: AppRole[] = [
    {
      pkid: 1,
      roleId: 'Admin',
      roleName: 'Administrator',
      permissionLevel: 1,
      description: '系統管理員',
      userCount: 3,
      users: [],
    },
    {
      pkid: 2,
      roleId: 'User',
      roleName: 'User',
      permissionLevel: 100,
      description: '一般使用者',
      userCount: 9,
      users: [],
    },
  ];

  beforeEach(async () => {
    sessionStorage.clear();

    service = jasmine.createSpyObj<AppRoleService>('AppRoleService', ['query', 'delete']);
    service.query.and.returnValue(of(roles));
    service.delete.and.returnValue(of(void 0));

    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [AppRoleList],
      providers: [
        provideNoopAnimations(),
        { provide: AppRoleService, useValue: service },
        { provide: Router, useValue: router },
        ConfirmationService,
        MessageService,
      ],
    }).compileComponents();

    confirmationService = TestBed.inject(ConfirmationService);
    messageService = TestBed.inject(MessageService);

    fixture = TestBed.createComponent(AppRoleList);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => sessionStorage.clear());

  it('loads roles on init and renders one row per role', () => {
    expect(service.query).toHaveBeenCalledTimes(1);

    const rows = fixture.nativeElement.querySelectorAll('tbody tr[data-testid^="role-row-"]');
    expect(rows.length).toBe(2);
    expect(fixture.nativeElement.textContent).toContain('Administrator');
    expect(fixture.nativeElement.textContent).toContain('系統管理員');
  });

  it('shows the n-n user count column', () => {
    const firstRow = fixture.nativeElement.querySelector('[data-testid="role-row-Admin"]');
    expect(firstRow.textContent).toContain('3');
  });

  it('applies the keyword filter, resets to page 1 and closes the drawer', () => {
    component['filters'].keyword = 'admin';
    component['filterVisible'].set(true);
    component['page'].set({ first: 20, rows: 20 });

    component['applyFilters']();

    expect(service.query).toHaveBeenCalledWith(
      jasmine.objectContaining({ keyword: 'admin' })
    );
    expect(component['page']().first).toBe(0);
    expect(component['filterVisible']()).toBeFalse();
  });

  it('filters by permission level range', () => {
    component['filters'].permissionLevelFrom = 50;
    component['filters'].permissionLevelTo = 200;

    component['applyFilters']();

    expect(service.query).toHaveBeenCalledWith(
      jasmine.objectContaining({ permissionLevelFrom: 50, permissionLevelTo: 200 })
    );
  });

  it('persists filters, sort and page to session storage', () => {
    component['filters'].keyword = 'admin';
    component['applyFilters']();
    component['onSort']({ field: 'roleName', order: -1 });
    component['onPage']({ first: 20, rows: 50 });

    expect(JSON.parse(sessionStorage.getItem('approle-list-filters')!).keyword).toBe('admin');
    expect(JSON.parse(sessionStorage.getItem('approle-list-sort')!)).toEqual({
      field: 'roleName',
      order: -1,
    });
    expect(JSON.parse(sessionStorage.getItem('approle-list-page')!)).toEqual({
      first: 20,
      rows: 50,
    });
  });

  it('restores persisted filters when the component is recreated', () => {
    sessionStorage.setItem('approle-list-filters', JSON.stringify({ keyword: 'user' }));

    const restored = TestBed.createComponent(AppRoleList);
    restored.detectChanges();

    expect(service.query).toHaveBeenCalledWith(jasmine.objectContaining({ keyword: 'user' }));
  });

  it('clears the filters', () => {
    component['filters'].keyword = 'admin';
    component['applyFilters']();

    component['clearFilters']();

    expect(component['filters']).toEqual({
      keyword: null,
      permissionLevelFrom: null,
      permissionLevelTo: null,
    });
    expect(service.query).toHaveBeenCalledWith({
      keyword: null,
      permissionLevelFrom: null,
      permissionLevelTo: null,
    });
  });

  it('deletes a role after confirmation and reloads the list', () => {
    spyOn(confirmationService, 'confirm').and.callFake((c: Confirmation) => {
      c.accept?.();
      return confirmationService;
    });
    service.query.calls.reset();

    component['confirmDelete'](roles[0]);

    expect(service.delete).toHaveBeenCalledWith('Admin');
    expect(service.query).toHaveBeenCalledTimes(1);
  });

  it('surfaces the API message when a role in use cannot be deleted', () => {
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
            error: { detail: '此角色仍有 3 位使用者，無法刪除。' },
          })
      )
    );

    component['confirmDelete'](roles[0]);

    expect(toast).toHaveBeenCalledWith(
      jasmine.objectContaining({
        severity: 'error',
        detail: '此角色仍有 3 位使用者，無法刪除。',
      })
    );
  });

  it('navigates to add, view and edit', () => {
    component['add']();
    expect(router.navigate).toHaveBeenCalledWith(['/approles/new']);

    component['view'](roles[0]);
    expect(router.navigate).toHaveBeenCalledWith(['/approles', 'Admin']);

    component['edit'](roles[0]);
    expect(router.navigate).toHaveBeenCalledWith(['/approles', 'Admin', 'edit']);
  });
});
