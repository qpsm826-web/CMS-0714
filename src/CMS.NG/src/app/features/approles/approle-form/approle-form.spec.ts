import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { RowAuditService } from '@core/services/row-audit.service';
import { MessageService } from 'primeng/api';

import { AppRole } from '@core/models/app-role.model';
import { AppUserLookup } from '@core/models/app-user-lookup.model';
import { AppRoleService } from '@core/services/app-role.service';
import { LookupService } from '@core/services/lookup.service';
import { AppRoleForm } from './approle-form';

describe('AppRoleForm', () => {
  let service: jasmine.SpyObj<AppRoleService>;
  let lookupService: jasmine.SpyObj<LookupService>;
  let router: jasmine.SpyObj<Router>;
  let messageService: MessageService;

  const users: AppUserLookup[] = [
    { userId: 'helen', userName: 'helen', isActive: true, label: 'helen (helen)' },
    { userId: 'Jenny_Tsao', userName: 'Jenny_Tsao', isActive: true, label: 'Jenny_Tsao (Jenny_Tsao)' },
  ];

  const admin: AppRole = {
    pkid: 1,
    roleId: 'Admin',
    roleName: 'Administrator',
    permissionLevel: 1,
    description: '系統管理員',
    userCount: 1,
    users: [users[0]],
  };

  /** Creates the component; passing a roleId puts it in edit mode. */
  function create(roleId?: string): ComponentFixture<AppRoleForm> {
    const fixture = TestBed.createComponent(AppRoleForm);
    if (roleId) {
      fixture.componentRef.setInput('id', roleId);
    }
    fixture.detectChanges();
    return fixture;
  }

  beforeEach(async () => {
    service = jasmine.createSpyObj<AppRoleService>('AppRoleService', [
      'getById',
      'create',
      'update',
    ]);
    service.getById.and.returnValue(of(admin));
    service.create.and.returnValue(of(admin));
    service.update.and.returnValue(of(admin));

    lookupService = jasmine.createSpyObj<LookupService>('LookupService', ['getAppUsers']);
    lookupService.getAppUsers.and.returnValue(of(users));

    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [AppRoleForm],
      providers: [
        provideNoopAnimations(),
        { provide: RowAuditService, useValue: { getForRecord: () => of([]) } },
        { provide: AppRoleService, useValue: service },
        { provide: LookupService, useValue: lookupService },
        { provide: Router, useValue: router },
        MessageService,
      ],
    }).compileComponents();

    messageService = TestBed.inject(MessageService);
  });

  describe('add mode', () => {
    let fixture: ComponentFixture<AppRoleForm>;
    let component: AppRoleForm;

    beforeEach(() => {
      fixture = create();
      component = fixture.componentInstance;
    });

    it('loads the user lookup and does not fetch a role', () => {
      expect(lookupService.getAppUsers).toHaveBeenCalled();
      expect(service.getById).not.toHaveBeenCalled();
      expect(component['users']()).toEqual(users);
    });

    it('shows the add title and leaves roleId editable, defaulting the permission level to 100', () => {
      expect(fixture.nativeElement.textContent).toContain('新增角色');
      expect(component['form'].controls.roleId.enabled).toBeTrue();
      expect(component['form'].controls.permissionLevel.value).toBe(100);
    });

    it('does not save an invalid form', () => {
      component['save']();

      expect(service.create).not.toHaveBeenCalled();
      expect(component['form'].controls.roleId.touched).toBeTrue();
    });

    it('creates the role with trimmed values and the selected users', () => {
      component['form'].patchValue({
        roleId: '  Editor  ',
        roleName: '  Editor  ',
        permissionLevel: 50,
        description: '  編輯  ',
        users: ['helen', 'Jenny_Tsao'],
      });

      component['save']();

      expect(service.create).toHaveBeenCalledWith({
        roleId: 'Editor',
        roleName: 'Editor',
        permissionLevel: 50,
        description: '編輯',
        users: ['helen', 'Jenny_Tsao'],
      });
      expect(service.update).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/approles']);
    });

    it('sends a null description when it is left blank', () => {
      component['form'].patchValue({ roleId: 'Editor', roleName: 'Editor', description: '' });

      component['save']();

      expect(service.create).toHaveBeenCalledWith(
        jasmine.objectContaining({ description: null })
      );
    });

    it('surfaces a duplicate-roleId conflict from the API', () => {
      const toast = spyOn(messageService, 'add');
      service.create.and.returnValue(
        throwError(
          () =>
            new HttpErrorResponse({
              status: 409,
              error: { detail: "角色代碼 'Admin' 已存在。" },
            })
        )
      );
      component['form'].patchValue({ roleId: 'Admin', roleName: 'Administrator' });

      component['save']();

      expect(toast).toHaveBeenCalledWith(
        jasmine.objectContaining({ severity: 'error', detail: "角色代碼 'Admin' 已存在。" })
      );
      expect(router.navigate).not.toHaveBeenCalled();
    });
  });

  describe('edit mode', () => {
    let fixture: ComponentFixture<AppRoleForm>;
    let component: AppRoleForm;

    beforeEach(() => {
      fixture = create('Admin');
      component = fixture.componentInstance;
    });

    it('loads the role and the user lookup in parallel', () => {
      expect(service.getById).toHaveBeenCalledWith('Admin');
      expect(lookupService.getAppUsers).toHaveBeenCalled();
    });

    it('patches the form, including the assigned users', () => {
      expect(component['form'].getRawValue()).toEqual({
        roleId: 'Admin',
        roleName: 'Administrator',
        permissionLevel: 1,
        description: '系統管理員',
        users: ['helen'],
      });
    });

    it('disables roleId because it is the primary key', () => {
      expect(component['form'].controls.roleId.disabled).toBeTrue();
      expect(fixture.nativeElement.textContent).toContain('編輯角色');
    });

    it('updates with the disabled roleId still in the payload', () => {
      component['form'].patchValue({
        roleName: 'Administrator v2',
        users: ['helen', 'Jenny_Tsao'],
      });

      component['save']();

      expect(service.update).toHaveBeenCalledWith({
        roleId: 'Admin',
        roleName: 'Administrator v2',
        permissionLevel: 1,
        description: '系統管理員',
        users: ['helen', 'Jenny_Tsao'],
      });
      expect(service.create).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/approles']);
    });

    it('cancels back to the list without saving', () => {
      component['cancel']();

      expect(service.update).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/approles']);
    });
  });
});
