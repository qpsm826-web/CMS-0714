import { Component, effect, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { MessageService } from 'primeng/api';

import { Partner } from '@core/models/partner.model';
import { PartnerService } from '@core/services/partner.service';
import { RowAuditBadge } from '@app/shared/components/row-audit-badge/row-audit-badge';

@Component({
  selector: 'app-partner-detail',
  imports: [ButtonModule, RowAuditBadge],
  templateUrl: './partner-detail.html',
  styleUrl: './partner-detail.scss',
})
export class PartnerDetail {
  private readonly service = inject(PartnerService);
  private readonly router = inject(Router);
  private readonly messageService = inject(MessageService);

  /** Bound from the :id route param (pkid — a numeric, server-generated PK). */
  readonly id = input.required<string>();

  protected readonly partner = signal<Partner | null>(null);
  protected readonly loading = signal(false);

  constructor() {
    effect(() => this.load(this.id()));
  }

  private load(id: string): void {
    this.loading.set(true);
    this.service.getById(Number(id)).subscribe({
      next: (partner) => {
        this.partner.set(partner);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '載入失敗',
          detail: `找不到合作廠商「${id}」。`,
        });
        this.router.navigate(['/partners']);
      },
    });
  }

  protected edit(): void {
    this.router.navigate(['/partners', this.id(), 'edit']);
  }

  protected back(): void {
    this.router.navigate(['/partners']);
  }
}
