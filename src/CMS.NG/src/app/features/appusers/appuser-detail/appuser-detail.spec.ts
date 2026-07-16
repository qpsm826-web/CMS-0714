import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { RowAuditService } from '@core/services/row-audit.service';
import { Confirmation, ConfirmationService, MessageService } from 'primeng/api';

import { AppUser } from '@core/models/app-user.model';
import { AppUserService } from '@core/services/app-user.service';
import { AuthService } from '@core/services/auth.service';
import { AppUserDetail } from './appuser-detail';

describe('AppUserDetail', () => {
  let fixture: ComponentFixture<AppUserDetail>;
  let component: AppUserDetail;
  let service: jasmine.SpyObj<AppUserService>;
  let router: jasmine.SpyObj<Router>;
  let confirmationService: ConfirmationService;
  let messageService: MessageService;

  // Real signal so the template's Admin-gated reset button reacts to the role.
  const isAdmin = signal(true);

  const helen: AppUser = {
    pkid: 1,
    userId: 'helen',
    userName: 'Helen Chen',
    isActive: true,
    passwordUpdatedTime: '2026-01-01T00:00:00',
    roleCount: 2,
    roles: [
      { roleId: 'Admin', roleName: 'Administrator', permissionLevel: 1, label: 'Administrator (Admin)' },
      { roleId: 'User', roleName: 'User', permissionLevel: 100, label: 'User (User)' },
    ],
  };

  beforeEach(async () => {
    isAdmin.set(true);
    service = jasmine.createSpyObj<AppUserService>('AppUserService', ['getById', 'resetPassword']);
    service.getById.and.returnValue(of(helen));
    service.resetPassword.and.returnValue(of(void 0));
    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [AppUserDetail],
      providers: [
        provideNoopAnimations(),
        { provide: RowAuditService, useValue: { getForRecord: () => of([]) } },
        { provide: AppUserService, useValue: service },
        { provide: AuthService, useValue: { isAdmin } },
        { provide: Router, useValue: router },
        ConfirmationService,
        MessageService,
      ],
    }).compileComponents();

    confirmationService = TestBed.inject(ConfirmationService);
    messageService = TestBed.inject(MessageService);

    fixture = TestBed.createComponent(AppUserDetail);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('id', 'helen');
    fixture.detectChanges();
  });

  it('loads the user named by the route param', () => {
    expect(service.getById).toHaveBeenCalledWith('helen');
  });

  it('renders the user fields read-only', () => {
    const text = fixture.nativeElement.textContent;
    expect(
      fixture.nativeElement.querySelector('[data-testid="detail-userid"]').textContent,
    ).toContain('helen');
    expect(text).toContain('Helen Chen');
    expect(fixture.nativeElement.querySelectorAll('input').length).toBe(0);
  });

  it('renders one chip per assigned role', () => {
    const chips = fixture.nativeElement.querySelectorAll('p-chip');
    expect(chips.length).toBe(2);
    expect(fixture.nativeElement.textContent).toContain('Administrator (Admin)');
  });

  it('resets the password after confirmation and reloads', () => {
    spyOn(confirmationService, 'confirm').and.callFake((c: Confirmation) => {
      c.accept?.();
      return confirmationService;
    });
    const toast = spyOn(messageService, 'add');
    service.getById.calls.reset();

    component['confirmResetPassword']();

    expect(service.resetPassword).toHaveBeenCalledWith('helen');
    expect(service.getById).toHaveBeenCalledWith('helen');
    expect(toast).toHaveBeenCalledWith(jasmine.objectContaining({ severity: 'success' }));
  });

  it('hides the reset-password button for a non-Admin', () => {
    expect(fixture.nativeElement.querySelector('[data-testid="reset-password-button"]')).toBeTruthy();

    isAdmin.set(false);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-testid="reset-password-button"]')).toBeNull();
  });

  it('navigates to the edit page', () => {
    fixture.nativeElement.querySelector('[data-testid="edit-button"] button').click();
    expect(router.navigate).toHaveBeenCalledWith(['/appusers', 'helen', 'edit']);
  });

  it('returns to the list when the user does not exist', () => {
    service.getById.and.returnValue(throwError(() => new HttpErrorResponse({ status: 404 })));

    const missing = TestBed.createComponent(AppUserDetail);
    missing.componentRef.setInput('id', 'ghost');
    missing.detectChanges();

    expect(router.navigate).toHaveBeenCalledWith(['/appusers']);
  });
});
