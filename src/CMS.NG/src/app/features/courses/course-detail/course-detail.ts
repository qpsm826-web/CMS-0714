import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { ConfirmationService, MessageService } from 'primeng/api';

import { Course } from '@core/models/course.model';
import { CourseService } from '@core/services/course.service';
import { toQrDataUrl } from '@core/utils/qr-code.util';
import { RowAuditBadge } from '@app/shared/components/row-audit-badge/row-audit-badge';

@Component({
  selector: 'app-course-detail',
  imports: [ButtonModule, TagModule, DatePipe, RowAuditBadge],
  templateUrl: './course-detail.html',
  styleUrl: './course-detail.scss',
})
export class CourseDetail {
  private readonly service = inject(CourseService);
  private readonly router = inject(Router);
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);

  /** Bound from the :id route param (pkid — a numeric, server-generated PK). */
  readonly id = input.required<string>();

  protected readonly course = signal<Course | null>(null);
  protected readonly loading = signal(false);

  /** True while the PDF export request is in flight — drives the button spinner and
   * guards against double-click double renders. */
  protected readonly exporting = signal(false);

  /** Public-site course URL encoded into the QR code. */
  protected readonly qrUrl = computed(() => {
    const c = this.course();
    return c ? `https://www.uuu.com.tw/Course/Show/${c.pkid}/${c.courseId}` : null;
  });

  /** PNG data URL of the rendered QR code; recomputed only when the URL changes. */
  protected readonly qrImage = computed(() => {
    const url = this.qrUrl();
    return url ? toQrDataUrl(url) : null;
  });

  constructor() {
    effect(() => this.load(this.id()));
  }

  private load(id: string): void {
    this.loading.set(true);
    this.service.getById(Number(id)).subscribe({
      next: (course) => {
        this.course.set(course);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '載入失敗',
          detail: `找不到課程「${id}」。`,
        });
        this.router.navigate(['/courses']);
      },
    });
  }

  protected viewPartner(pkid: number): void {
    this.router.navigate(['/partners', pkid]);
  }

  protected viewCourseGroup(pkid: number): void {
    this.router.navigate(['/course-groups', pkid]);
  }

  protected viewPublishStatus(pkid: number): void {
    this.router.navigate(['/publish-statuses', pkid]);
  }

  /** Downloads the generated QR code as a PNG file named after the course. */
  protected downloadQr(): void {
    const image = this.qrImage();
    const c = this.course();
    if (!image || !c) return;

    const link = document.createElement('a');
    link.href = image;
    link.download = `qrcode-${c.courseId}.png`;
    link.click();
  }

  /** The PDF is partner-facing — a draft leaving the building should be deliberate.
   * Interim published check (no canonical flag exists): anything but an exact 已發布,
   * including unknown statuses, gets the safety confirm. TODOS.md tracks the upgrade
   * to a confirmed publishStatusPkid constant. */
  protected exportPdf(): void {
    const c = this.course();
    if (!c || this.exporting()) return;

    if (c.publishStatus?.description === '已發布') {
      this.downloadPdf(c);
      return;
    }

    this.confirmationService.confirm({
      header: '匯出 PDF',
      message: '此課程尚未發布，確定要匯出嗎？',
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: '確定匯出',
      rejectLabel: '取消',
      defaultFocus: 'reject',
      accept: () => this.downloadPdf(c),
    });
  }

  private downloadPdf(c: Course): void {
    this.exporting.set(true);
    this.service.exportPdf(c.pkid).subscribe({
      next: (blob) => {
        this.exporting.set(false);
        // Blob + programmatic anchor ignores the server's Content-Disposition, so the
        // filename is built here — mirrored by CoursesController.GetPdf; keep in sync.
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = `課程簡介-${c.courseId}-${compactDate(new Date())}.pdf`;
        link.click();
        URL.revokeObjectURL(url);
      },
      error: (error: HttpErrorResponse) => {
        this.exporting.set(false);
        if (error.status === 401) return; // the interceptor owns the 401 redirect
        void this.toastExportError(error);
      },
    });
  }

  /** With responseType 'blob' the error body arrives as a Blob — and on this branch
   * 404/500 bodies can be empty, so the ProblemDetails parse must never throw. */
  private async toastExportError(error: HttpErrorResponse): Promise<void> {
    let detail = '無法匯出 PDF。';
    if (error.error instanceof Blob) {
      try {
        const parsed: unknown = JSON.parse(await error.error.text());
        const problem = parsed as { detail?: string };
        if (problem?.detail) {
          detail = problem.detail;
        }
      } catch {
        // Empty or non-JSON error body — keep the generic message.
      }
    }
    this.messageService.add({ severity: 'error', summary: '匯出失敗', detail });
  }

  protected edit(): void {
    this.router.navigate(['/courses', this.id(), 'edit']);
  }

  protected back(): void {
    this.router.navigate(['/courses']);
  }
}

/** yyyyMMdd in the admin's local date — the filename mirrors the server's format. */
function compactDate(date: Date): string {
  const yyyy = date.getFullYear();
  const mm = String(date.getMonth() + 1).padStart(2, '0');
  const dd = String(date.getDate()).padStart(2, '0');
  return `${yyyy}${mm}${dd}`;
}
