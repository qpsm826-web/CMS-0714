import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { MessageService } from 'primeng/api';

import { AppUser } from '@core/models/app-user.model';
import { AppRoleLookup } from '@core/models/app-role-lookup.model';
import { AppUserService } from '@core/services/app-user.service';
import { LookupService } from '@core/services/lookup.service';
import { AppUserForm } from './appuser-form';

describe('AppUserForm', () => {
  let service: jasmine.SpyObj<AppUserService>;
  let lookupService: jasmine.SpyObj<LookupService>;
  let router: jasmine.SpyObj<Router>;
  let messageService: MessageService;

  const roles: AppRoleLookup[] = [
    { roleId: 'Admin', roleName: 'Administrator', permissionLevel: 1, label: 'Administrator (Admin)' },
    { roleId: 'User', roleName: 'User', permissionLevel: 100, label: 'User (User)' },
  ];

  const helen: AppUser = {
    pkid: 1,
    userId: 'helen',
    userName: 'Helen Chen',
    isActive: true,
    passwordUpdatedTime: null,
    roleCount: 1,
    roles: [roles[0]],
  };

  /** Creates the component; passing a userId puts it in edit mode. */
  function create(userId?: string): ComponentFixture<AppUserForm> {
    const fixture = TestBed.createComponent(AppUserForm);
    if (userId) {
      fixture.componentRef.setInput('id', userId);
    }
    fixture.detectChanges();
    return fixture;
  }

  beforeEach(async () => {
    service = jasmine.createSpyObj<AppUserService>('AppUserService', ['getById', 'create', 'update']);
    service.getById.and.returnValue(of(helen));
    service.create.and.returnValue(of(helen));
    service.update.and.returnValue(of(helen));

    lookupService = jasmine.createSpyObj<LookupService>('LookupService', ['getAppRoles']);
    lookupService.getAppRoles.and.returnValue(of(roles));

    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [AppUserForm],
      providers: [
        provideNoopAnimations(),
        { provide: AppUserService, useValue: service },
        { provide: LookupService, useValue: lookupService },
        { provide: Router, useValue: router },
        MessageService,
      ],
    }).compileComponents();

    messageService = TestBed.inject(MessageService);
  });

  describe('add mode', () => {
    let fixture: ComponentFixture<AppUserForm>;
    let component: AppUserForm;

    beforeEach(() => {
      fixture = create();
      component = fixture.componentInstance;
    });

    it('loads the role lookup and does not fetch a user', () => {
      expect(lookupService.getAppRoles).toHaveBeenCalled();
      expect(service.getById).not.toHaveBeenCalled();
      expect(component['roles']()).toEqual(roles);
    });

    it('shows the add title, leaves userId editable and defaults isActive to true', () => {
      expect(fixture.nativeElement.textContent).toContain('新增使用者');
      expect(component['form'].controls.userId.enabled).toBeTrue();
      expect(component['form'].controls.isActive.value).toBeTrue();
    });

    it('does not save an invalid form', () => {
      component['save']();

      expect(service.create).not.toHaveBeenCalled();
      expect(component['form'].controls.userId.touched).toBeTrue();
    });

    it('creates the user with trimmed values and the selected roles', () => {
      component['form'].patchValue({
        userId: '  editor  ',
        userName: '  Ed Itor  ',
        isActive: false,
        roles: ['Admin', 'User'],
      });

      component['save']();

      expect(service.create).toHaveBeenCalledWith({
        userId: 'editor',
        userName: 'Ed Itor',
        isActive: false,
        roles: ['Admin', 'User'],
      });
      expect(service.update).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/appusers']);
    });

    it('surfaces a duplicate-userId conflict from the API', () => {
      const toast = spyOn(messageService, 'add');
      service.create.and.returnValue(
        throwError(
          () =>
            new HttpErrorResponse({
              status: 409,
              error: { detail: "使用者帳號 'helen' 已存在。" },
            }),
        ),
      );
      component['form'].patchValue({ userId: 'helen', userName: 'Helen Chen' });

      component['save']();

      expect(toast).toHaveBeenCalledWith(
        jasmine.objectContaining({ severity: 'error', detail: "使用者帳號 'helen' 已存在。" }),
      );
      expect(router.navigate).not.toHaveBeenCalled();
    });
  });

  describe('edit mode', () => {
    let fixture: ComponentFixture<AppUserForm>;
    let component: AppUserForm;

    beforeEach(() => {
      fixture = create('helen');
      component = fixture.componentInstance;
    });

    it('loads the user and the role lookup in parallel', () => {
      expect(service.getById).toHaveBeenCalledWith('helen');
      expect(lookupService.getAppRoles).toHaveBeenCalled();
    });

    it('patches the form, including the assigned roles', () => {
      expect(component['form'].getRawValue()).toEqual({
        userId: 'helen',
        userName: 'Helen Chen',
        isActive: true,
        roles: ['Admin'],
      });
    });

    it('disables userId because it is the primary key', () => {
      expect(component['form'].controls.userId.disabled).toBeTrue();
      expect(fixture.nativeElement.textContent).toContain('編輯使用者');
    });

    it('updates with the disabled userId still in the payload', () => {
      component['form'].patchValue({
        userName: 'Helen C.',
        isActive: false,
        roles: ['Admin', 'User'],
      });

      component['save']();

      expect(service.update).toHaveBeenCalledWith({
        userId: 'helen',
        userName: 'Helen C.',
        isActive: false,
        roles: ['Admin', 'User'],
      });
      expect(service.create).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/appusers']);
    });

    it('cancels back to the list without saving', () => {
      component['cancel']();

      expect(service.update).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/appusers']);
    });
  });
});
