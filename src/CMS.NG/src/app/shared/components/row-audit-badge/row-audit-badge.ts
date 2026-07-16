import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { DialogModule } from 'primeng/dialog';

import { RowAuditEntry } from '@core/models/row-audit.model';
import { RowAuditService } from '@core/services/row-audit.service';

/**
 * A reusable toolbar badge showing one record's Row Audit history. Drop it into any detail/form
 * page's toolbar with the page's `tableName` and the record's `pkid`:
 *
 *   <app-row-audit-badge [tableName]="'Course'" [pkid]="course()?.pkid ?? null" />
 *
 * On load it fetches the record's history and shows the most recent change inline on the badge; the
 * badge opens a dialog with the full trail. When there is no pkid yet (an unsaved "add" form) or no
 * history, it shows a neutral empty state and makes no request.
 */
@Component({
  selector: 'app-row-audit-badge',
  imports: [DialogModule, DatePipe],
  templateUrl: './row-audit-badge.html',
  styleUrl: './row-audit-badge.scss',
})
export class RowAuditBadge {
  private readonly service = inject(RowAuditService);

  /** The audited table name, e.g. "Course" — must match what the repository writes. */
  readonly tableName = input.required<string>();

  /** The record's pkid. Null/absent (add mode) means "no history to show". */
  readonly pkid = input<number | null>(null);

  protected readonly entries = signal<RowAuditEntry[]>([]);
  /** True once a fetch has resolved (or been skipped), so the empty state only shows when settled. */
  protected readonly loaded = signal(false);
  protected readonly dialogVisible = signal(false);

  /** The most recent change (the API returns newest first), shown inline on the badge. */
  protected readonly latest = computed(() => this.entries()[0] ?? null);

  constructor() {
    effect(() => {
      const tableName = this.tableName();
      const pkid = this.pkid();

      if (!tableName || pkid == null || pkid <= 0) {
        // Add mode / no record yet — nothing to fetch.
        this.entries.set([]);
        this.loaded.set(true);
        return;
      }

      this.fetch(tableName, pkid);
    });
  }

  private fetch(tableName: string, pkid: number): void {
    this.service.getForRecord(tableName, pkid).subscribe({
      next: (entries) => {
        this.entries.set(entries);
        this.loaded.set(true);
      },
      error: () => {
        this.entries.set([]);
        this.loaded.set(true);
      },
    });
  }

  protected openHistory(): void {
    this.dialogVisible.set(true);
  }
}
