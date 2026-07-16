import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { RowAuditService } from '@core/services/row-audit.service';
import { MessageService } from 'primeng/api';

import { PublishStatus } from '@core/models/publish-status.model';
import { PublishStatusService } from '@core/services/publish-status.service';
import { PublishStatusDetail } from './publish-status-detail';

describe('PublishStatusDetail', () => {
  let fixture: ComponentFixture<PublishStatusDetail>;
  let service: jasmine.SpyObj<PublishStatusService>;
  let router: jasmine.SpyObj<Router>;

  const draft: PublishStatus = {
    pkid: 1,
    description: '草稿',
    isDraft: true,
    isPublished: false,
    isDiscontinued: false,
  };

  beforeEach(async () => {
    service = jasmine.createSpyObj<PublishStatusService>('PublishStatusService', ['getById']);
    service.getById.and.returnValue(of(draft));
    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [PublishStatusDetail],
      providers: [
        provideNoopAnimations(),
        { provide: RowAuditService, useValue: { getForRecord: () => of([]) } },
        { provide: PublishStatusService, useValue: service },
        { provide: Router, useValue: router },
        MessageService,
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PublishStatusDetail);
    fixture.componentRef.setInput('id', '1');
    fixture.detectChanges();
  });

  it('loads the status named by the route param, converting it to a number', () => {
    expect(service.getById).toHaveBeenCalledWith(1);
  });

  it('renders the status fields read-only', () => {
    const text = fixture.nativeElement.textContent;
    expect(
      fixture.nativeElement.querySelector('[data-testid="detail-pkid"]').textContent
    ).toContain('1');
    expect(text).toContain('草稿');
    expect(fixture.nativeElement.querySelectorAll('input').length).toBe(0);
  });

  it('navigates to the edit page', () => {
    fixture.nativeElement.querySelector('[data-testid="edit-button"] button').click();
    expect(router.navigate).toHaveBeenCalledWith(['/publish-statuses', '1', 'edit']);
  });

  it('returns to the list when the status does not exist', () => {
    service.getById.and.returnValue(throwError(() => new HttpErrorResponse({ status: 404 })));

    const missing = TestBed.createComponent(PublishStatusDetail);
    missing.componentRef.setInput('id', '99');
    missing.detectChanges();

    expect(router.navigate).toHaveBeenCalledWith(['/publish-statuses']);
  });
});
