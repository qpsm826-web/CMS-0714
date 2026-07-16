import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { RowAuditService } from '@core/services/row-audit.service';
import { MessageService } from 'primeng/api';

import { AppRole } from '@core/models/app-role.model';
import { AppRoleService } from '@core/services/app-role.service';
import { AppRoleDetail } from './approle-detail';

describe('AppRoleDetail', () => {
  let fixture: ComponentFixture<AppRoleDetail>;
  let service: jasmine.SpyObj<AppRoleService>;
  let router: jasmine.SpyObj<Router>;

  const admin: AppRole = {
    pkid: 1,
    roleId: 'Admin',
    roleName: 'Administrator',
    permissionLevel: 1,
    description: '系統管理員',
    userCount: 2,
    users: [
      { userId: 'helen', userName: 'helen', isActive: true, label: 'helen (helen)' },
      {
        userId: 'miles@uuu.com.tw',
        userName: 'Miles Sun',
        isActive: true,
        label: 'Miles Sun (miles@uuu.com.tw)',
      },
    ],
  };

  beforeEach(async () => {
    service = jasmine.createSpyObj<AppRoleService>('AppRoleService', ['getById']);
    service.getById.and.returnValue(of(admin));
    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [AppRoleDetail],
      providers: [
        provideNoopAnimations(),
        { provide: RowAuditService, useValue: { getForRecord: () => of([]) } },
        { provide: AppRoleService, useValue: service },
        { provide: Router, useValue: router },
        MessageService,
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AppRoleDetail);
    fixture.componentRef.setInput('id', 'Admin');
    fixture.detectChanges();
  });

  it('loads the role named by the route param', () => {
    expect(service.getById).toHaveBeenCalledWith('Admin');
  });

  it('renders the role fields read-only', () => {
    const text = fixture.nativeElement.textContent;
    expect(fixture.nativeElement.querySelector('[data-testid="detail-roleid"]').textContent).toContain(
      'Admin'
    );
    expect(text).toContain('Administrator');
    expect(text).toContain('系統管理員');
    expect(fixture.nativeElement.querySelectorAll('input').length).toBe(0);
  });

  it('renders one chip per assigned user', () => {
    const chips = fixture.nativeElement.querySelectorAll('p-chip');
    expect(chips.length).toBe(2);
    expect(fixture.nativeElement.textContent).toContain('Miles Sun (miles@uuu.com.tw)');
  });

  it('navigates to the edit page', () => {
    fixture.nativeElement.querySelector('[data-testid="edit-button"] button').click();
    expect(router.navigate).toHaveBeenCalledWith(['/approles', 'Admin', 'edit']);
  });

  it('returns to the list when the role does not exist', () => {
    service.getById.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 404 }))
    );

    const missing = TestBed.createComponent(AppRoleDetail);
    missing.componentRef.setInput('id', 'Ghost');
    missing.detectChanges();

    expect(router.navigate).toHaveBeenCalledWith(['/approles']);
  });
});
