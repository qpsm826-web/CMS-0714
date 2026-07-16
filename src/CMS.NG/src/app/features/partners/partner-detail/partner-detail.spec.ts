import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { RowAuditService } from '@core/services/row-audit.service';
import { MessageService } from 'primeng/api';

import { Partner } from '@core/models/partner.model';
import { PartnerService } from '@core/services/partner.service';
import { PartnerDetail } from './partner-detail';

describe('PartnerDetail', () => {
  let fixture: ComponentFixture<PartnerDetail>;
  let service: jasmine.SpyObj<PartnerService>;
  let router: jasmine.SpyObj<Router>;

  const acme: Partner = {
    pkid: 1,
    name: 'Acme',
    appKey: 'ACME',
    nameOnPartnerMenu: 'Acme 合作夥伴',
    nameOnCourseDetailPage: 'Acme',
    displayOrder: 1,
    imageFilename: 'acme.png',
  };

  beforeEach(async () => {
    service = jasmine.createSpyObj<PartnerService>('PartnerService', ['getById']);
    service.getById.and.returnValue(of(acme));
    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [PartnerDetail],
      providers: [
        provideNoopAnimations(),
        { provide: RowAuditService, useValue: { getForRecord: () => of([]) } },
        { provide: PartnerService, useValue: service },
        { provide: Router, useValue: router },
        MessageService,
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PartnerDetail);
    fixture.componentRef.setInput('id', '1');
    fixture.detectChanges();
  });

  it('loads the partner named by the route param, converting it to a number', () => {
    expect(service.getById).toHaveBeenCalledWith(1);
  });

  it('renders the partner fields read-only', () => {
    const text = fixture.nativeElement.textContent;
    expect(
      fixture.nativeElement.querySelector('[data-testid="detail-pkid"]').textContent
    ).toContain('1');
    expect(text).toContain('Acme');
    expect(fixture.nativeElement.querySelectorAll('input').length).toBe(0);
  });

  it('navigates to the edit page', () => {
    fixture.nativeElement.querySelector('[data-testid="edit-button"] button').click();
    expect(router.navigate).toHaveBeenCalledWith(['/partners', '1', 'edit']);
  });

  it('returns to the list when the partner does not exist', () => {
    service.getById.and.returnValue(throwError(() => new HttpErrorResponse({ status: 404 })));

    const missing = TestBed.createComponent(PartnerDetail);
    missing.componentRef.setInput('id', '99');
    missing.detectChanges();

    expect(router.navigate).toHaveBeenCalledWith(['/partners']);
  });
});
