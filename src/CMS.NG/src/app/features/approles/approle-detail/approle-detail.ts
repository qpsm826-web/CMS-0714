import { Component, effect, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { ChipModule } from 'primeng/chip';
import { MessageService } from 'primeng/api';

import { AppRole } from '@core/models/app-role.model';
import { AppRoleService } from '@core/services/app-role.service';
import { RowAuditBadge } from '@app/shared/components/row-audit-badge/row-audit-badge';

@Component({
  selector: 'app-approle-detail',
  imports: [ButtonModule, ChipModule, RowAuditBadge],
  templateUrl: './approle-detail.html',
  styleUrl: './approle-detail.scss',
})
export class AppRoleDetail {
  private readonly service = inject(AppRoleService);
  private readonly router = inject(Router);
  private readonly messageService = inject(MessageService);

  /** Bound from the :id route param (roleId — a string PK). */
  readonly id = input.required<string>();

  protected readonly role = signal<AppRole | null>(null);
  protected readonly loading = signal(false);

  constructor() {
    effect(() => this.load(this.id()));
  }

  private load(roleId: string): void {
    this.loading.set(true);
    this.service.getById(roleId).subscribe({
      next: (role) => {
        this.role.set(role);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '載入失敗',
          detail: `找不到角色「${roleId}」。`,
        });
        this.router.navigate(['/approles']);
      },
    });
  }

  protected edit(): void {
    this.router.navigate(['/approles', this.id(), 'edit']);
  }

  protected back(): void {
    this.router.navigate(['/approles']);
  }
}
