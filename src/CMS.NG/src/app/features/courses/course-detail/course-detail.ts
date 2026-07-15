import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { MessageService } from 'primeng/api';

import { Course } from '@core/models/course.model';
import { CourseService } from '@core/services/course.service';
import { toQrDataUrl } from '@core/utils/qr-code.util';

@Component({
  selector: 'app-course-detail',
  imports: [ButtonModule, TagModule, DatePipe],
  templateUrl: './course-detail.html',
  styleUrl: './course-detail.scss',
})
export class CourseDetail {
  private readonly service = inject(CourseService);
  private readonly router = inject(Router);
  private readonly messageService = inject(MessageService);

  /** Bound from the :id route param (pkid — a numeric, server-generated PK). */
  readonly id = input.required<string>();

  protected readonly course = signal<Course | null>(null);
  protected readonly loading = signal(false);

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

  protected edit(): void {
    this.router.navigate(['/courses', this.id(), 'edit']);
  }

  protected back(): void {
    this.router.navigate(['/courses']);
  }
}
