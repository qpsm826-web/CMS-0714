import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError, Subject } from 'rxjs';
import { Confirmation, ConfirmationService, MessageService } from 'primeng/api';
import { RowAuditService } from '@core/services/row-audit.service';

import { Course } from '@core/models/course.model';
import { CourseService } from '@core/services/course.service';
import { CourseDetail } from './course-detail';

describe('CourseDetail', () => {
  let fixture: ComponentFixture<CourseDetail>;
  let service: jasmine.SpyObj<CourseService>;
  let router: jasmine.SpyObj<Router>;
  let confirmationService: ConfirmationService;
  let messageService: MessageService;

  const alpha: Course = {
    pkid: 1,
    title: 'Alpha 課程',
    officialTitle: null,
    courseId: 'C001',
    prodCourseId: 'P001',
    friendlyUrl: 'alpha-course',
    displayOrder: 1,
    partnerPkid: 10,
    courseGroupPkid: 20,
    publishStatusPkid: 1,
    scheduleOn: '2026-01-01',
    scheduleOff: '2036-01-01',
    hour: 8,
    listPrice: 10000,
    learningCredit: 1.5,
    material: null,
    objective: null,
    target: null,
    prerequisites: null,
    outline: null,
    towardCertOrExam: null,
    note: null,
    otherInfo: null,
    canRepeat: false,
    partner: { pkid: 10, name: 'Acme' },
    courseGroup: { pkid: 20, description: '認證班' },
    publishStatus: { pkid: 1, description: '已發布' },
    certificationCount: 1,
    jobCategoryCount: 1,
    certifications: [{ pkid: 1, title: 'MCSA', partnerPkid: 10 }],
    jobCategories: [{ pkid: 1, description: 'IT 管理' }],
  };

  beforeEach(async () => {
    service = jasmine.createSpyObj<CourseService>('CourseService', ['getById', 'exportPdf']);
    service.getById.and.returnValue(of(alpha));
    service.exportPdf.and.returnValue(of(new Blob(['%PDF-fake'], { type: 'application/pdf' })));
    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [CourseDetail],
      providers: [
        provideNoopAnimations(),
        { provide: RowAuditService, useValue: { getForRecord: () => of([]) } },
        { provide: CourseService, useValue: service },
        { provide: Router, useValue: router },
        MessageService,
        ConfirmationService,
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CourseDetail);
    fixture.componentRef.setInput('id', '1');
    fixture.detectChanges();
    confirmationService = TestBed.inject(ConfirmationService);
    messageService = TestBed.inject(MessageService);
  });

  it('loads the course named by the route param, converting it to a number', () => {
    expect(service.getById).toHaveBeenCalledWith(1);
  });

  it('renders the course fields read-only, including nav objects and n-n chips', () => {
    const text = fixture.nativeElement.textContent;
    expect(
      fixture.nativeElement.querySelector('[data-testid="detail-pkid"]').textContent,
    ).toContain('1');
    expect(text).toContain('Alpha 課程');
    expect(text).toContain('Acme');
    expect(text).toContain('認證班');
    expect(text).toContain('MCSA');
    expect(text).toContain('IT 管理');
    expect(fixture.nativeElement.querySelectorAll('input').length).toBe(0);
  });

  it('navigates to the partner detail page', () => {
    component()['viewPartner'](10);
    expect(router.navigate).toHaveBeenCalledWith(['/partners', 10]);
  });

  it('navigates to the edit page', () => {
    fixture.nativeElement.querySelector('[data-testid="edit-button"] button').click();
    expect(router.navigate).toHaveBeenCalledWith(['/courses', '1', 'edit']);
  });

  it('encodes the public-site URL built from the pkid and courseId into the QR code', () => {
    expect(component()['qrUrl']()).toBe('https://www.uuu.com.tw/Course/Show/1/C001');
    // The rendered image is a real PNG produced from that URL.
    expect(component()['qrImage']()).toMatch(/^data:image\/png/);
  });

  it('shows the courseId as the QR code title', () => {
    const title = fixture.nativeElement.querySelector('[data-testid="qr-title"]');
    expect(title.textContent).toContain('C001');
    expect(fixture.nativeElement.querySelector('[data-testid="qr-image"]').src).toMatch(
      /^data:image\/png/,
    );
  });

  it('downloads the QR code as a PNG image named after the course', () => {
    const realCreate = document.createElement.bind(document);
    const anchor = realCreate('a') as HTMLAnchorElement;
    spyOn(anchor, 'click');
    spyOn(document, 'createElement').and.callFake((tag: string) =>
      tag === 'a' ? anchor : realCreate(tag),
    );

    fixture.nativeElement.querySelector('[data-testid="qr-download"] button').click();

    expect(anchor.click).toHaveBeenCalled();
    expect(anchor.href).toMatch(/^data:image\/png/);
    expect(anchor.download).toBe('qrcode-C001.png');
  });

  describe('匯出 PDF', () => {
    function clickExport(): void {
      fixture.nativeElement.querySelector('[data-testid="export-pdf-button"] button').click();
    }

    /** Blob.text() resolves past whenStable() — flush two macrotask rounds. */
    async function flushAsync(): Promise<void> {
      await new Promise((resolve) => setTimeout(resolve));
      await new Promise((resolve) => setTimeout(resolve));
    }

    /** The blob → text() → JSON.parse → toast chain settles over a variable number of
     * micro/macrotask rounds (the empty-blob path occasionally needs an extra tick), so a
     * fixed flush count is flaky — poll until the toast fires instead, bounded. */
    async function flushUntilToast(): Promise<void> {
      const add = messageService.add as jasmine.Spy;
      for (let i = 0; i < 50 && !add.calls.any(); i++) {
        await new Promise((resolve) => setTimeout(resolve));
      }
    }

    function stubAnchor(): HTMLAnchorElement {
      const realCreate = document.createElement.bind(document);
      const anchor = realCreate('a') as HTMLAnchorElement;
      spyOn(anchor, 'click');
      spyOn(document, 'createElement').and.callFake((tag: string) =>
        tag === 'a' ? anchor : realCreate(tag),
      );
      spyOn(URL, 'createObjectURL').and.returnValue('blob:fake');
      spyOn(URL, 'revokeObjectURL');
      return anchor;
    }

    it('exports a published course directly, naming the file 課程簡介-{courseId}-{yyyyMMdd}.pdf', () => {
      const anchor = stubAnchor();

      clickExport();

      expect(service.exportPdf).toHaveBeenCalledWith(1);
      expect(anchor.click).toHaveBeenCalled();
      expect(anchor.download).toMatch(/^課程簡介-C001-\d{8}\.pdf$/);
      expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:fake');
    });

    it('asks for confirmation before exporting an unpublished course, and exports on accept', () => {
      component()['course'].set({ ...alpha, publishStatus: { pkid: 2, description: '草稿' } });
      let captured: Confirmation | undefined;
      spyOn(confirmationService, 'confirm').and.callFake((confirmation: Confirmation) => {
        captured = confirmation;
        return confirmationService;
      });
      stubAnchor();

      clickExport();

      expect(service.exportPdf).not.toHaveBeenCalled();
      expect(captured!.message).toBe('此課程尚未發布，確定要匯出嗎？');
      expect(captured!.defaultFocus).toBe('reject');

      captured!.accept!();
      expect(service.exportPdf).toHaveBeenCalledWith(1);
    });

    it('does nothing when the unpublished confirm is rejected', () => {
      component()['course'].set({ ...alpha, publishStatus: { pkid: 2, description: '草稿' } });
      spyOn(confirmationService, 'confirm').and.returnValue(confirmationService);

      clickExport();

      expect(confirmationService.confirm).toHaveBeenCalled();
      expect(service.exportPdf).not.toHaveBeenCalled();
    });

    it('fails safe: an unknown publish status also gets the confirm dialog', () => {
      component()['course'].set({ ...alpha, publishStatus: null });
      spyOn(confirmationService, 'confirm').and.returnValue(confirmationService);

      clickExport();

      expect(confirmationService.confirm).toHaveBeenCalled();
      expect(service.exportPdf).not.toHaveBeenCalled();
    });

    it('ignores clicks while an export is already in flight', () => {
      service.exportPdf.and.returnValue(new Subject<Blob>()); // never resolves

      clickExport();
      clickExport();

      expect(service.exportPdf).toHaveBeenCalledTimes(1);
      expect(component()['exporting']()).toBeTrue();
    });

    it('toasts the ProblemDetails detail from a JSON error blob', async () => {
      spyOn(messageService, 'add');
      service.exportPdf.and.returnValue(
        throwError(
          () =>
            new HttpErrorResponse({
              status: 500,
              error: new Blob([JSON.stringify({ detail: '伺服器忙碌中。' })], {
                type: 'application/json',
              }),
            }),
        ),
      );

      clickExport();
      await flushUntilToast();

      expect(messageService.add).toHaveBeenCalledWith(
        jasmine.objectContaining({ severity: 'error', detail: '伺服器忙碌中。' }),
      );
      expect(component()['exporting']()).toBeFalse();
    });

    it('falls back to a generic message when the error blob is empty (no middleware on this branch)', async () => {
      spyOn(messageService, 'add');
      service.exportPdf.and.returnValue(
        throwError(
          () => new HttpErrorResponse({ status: 500, error: new Blob([], { type: 'text/plain' }) }),
        ),
      );

      clickExport();
      await flushUntilToast();

      expect(messageService.add).toHaveBeenCalledWith(
        jasmine.objectContaining({ severity: 'error', detail: '無法匯出 PDF。' }),
      );
    });

    it('stays silent on 401 — the interceptor owns the redirect', async () => {
      spyOn(messageService, 'add');
      service.exportPdf.and.returnValue(
        throwError(() => new HttpErrorResponse({ status: 401, error: new Blob([]) })),
      );

      clickExport();
      await flushAsync();

      expect(messageService.add).not.toHaveBeenCalled();
      expect(component()['exporting']()).toBeFalse();
    });
  });

  it('returns to the list when the course does not exist', () => {
    service.getById.and.returnValue(throwError(() => new HttpErrorResponse({ status: 404 })));

    const missing = TestBed.createComponent(CourseDetail);
    missing.componentRef.setInput('id', '99');
    missing.detectChanges();

    expect(router.navigate).toHaveBeenCalledWith(['/courses']);
  });

  function component(): CourseDetail {
    return fixture.componentInstance;
  }
});
