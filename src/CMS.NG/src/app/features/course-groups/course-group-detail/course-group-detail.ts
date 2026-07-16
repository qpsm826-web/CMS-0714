import { Component, effect, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { MessageService } from 'primeng/api';

import { CourseGroup } from '@core/models/course-group.model';
import { CourseGroupService } from '@core/services/course-group.service';
import { RowAuditBadge } from '@app/shared/components/row-audit-badge/row-audit-badge';

@Component({
  selector: 'app-course-group-detail',
  imports: [ButtonModule, RowAuditBadge],
  templateUrl: './course-group-detail.html',
  styleUrl: './course-group-detail.scss',
})
export class CourseGroupDetail {
  private readonly service = inject(CourseGroupService);
  private readonly router = inject(Router);
  private readonly messageService = inject(MessageService);

  /** Bound from the :id route param (pkid — a numeric, server-generated PK). */
  readonly id = input.required<string>();

  protected readonly courseGroup = signal<CourseGroup | null>(null);
  protected readonly loading = signal(false);

  constructor() {
    effect(() => this.load(this.id()));
  }

  private load(id: string): void {
    this.loading.set(true);
    this.service.getById(Number(id)).subscribe({
      next: (courseGroup) => {
        this.courseGroup.set(courseGroup);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '載入失敗',
          detail: `找不到課程群組「${id}」。`,
        });
        this.router.navigate(['/course-groups']);
      },
    });
  }

  protected edit(): void {
    this.router.navigate(['/course-groups', this.id(), 'edit']);
  }

  protected back(): void {
    this.router.navigate(['/course-groups']);
  }
}
