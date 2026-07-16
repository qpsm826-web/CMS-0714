import { Component, effect, inject, input, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { ChipModule } from 'primeng/chip';
import { TagModule } from 'primeng/tag';
import { ConfirmationService, MessageService } from 'primeng/api';
import { HttpErrorResponse } from '@angular/common/http';

import { AppUser } from '@core/models/app-user.model';
import { AppUserService } from '@core/services/app-user.service';
import { AuthService } from '@core/services/auth.service';
import { RowAuditBadge } from '@app/shared/components/row-audit-badge/row-audit-badge';

@Component({
  selector: 'app-appuser-detail',
  imports: [DatePipe, ButtonModule, ChipModule, TagModule, RowAuditBadge],
  templateUrl: './appuser-detail.html',
  styleUrl: './appuser-detail.scss',
})
export class AppUserDetail {
  private readonly service = inject(AppUserService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly messageService = inject(MessageService);

  /** Bound from the :id route param (userId — a string PK). */
  readonly id = input.required<string>();

  /** Reset-to-default is an Admin-only action; the button is hidden for everyone else. */
  protected readonly isAdmin = this.auth.isAdmin;

  protected readonly user = signal<AppUser | null>(null);
  protected readonly loading = signal(false);

  constructor() {
    effect(() => this.load(this.id()));
  }

  private load(userId: string): void {
    this.loading.set(true);
    this.service.getById(userId).subscribe({
      next: (user) => {
        this.user.set(user);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '載入失敗',
          detail: `找不到使用者「${userId}」。`,
        });
        this.router.navigate(['/appusers']);
      },
    });
  }

  protected edit(): void {
    this.router.navigate(['/appusers', this.id(), 'edit']);
  }

  protected back(): void {
    this.router.navigate(['/appusers']);
  }

  protected confirmResetPassword(): void {
    const user = this.user();
    if (!user) {
      return;
    }

    this.confirmationService.confirm({
      header: '重設密碼',
      message: `確定要將使用者「${user.userName}」的密碼重設為系統預設密碼？`,
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: '重設',
      rejectLabel: '取消',
      accept: () => this.resetPassword(user),
    });
  }

  private resetPassword(user: AppUser): void {
    this.service.resetPassword(user.userId).subscribe({
      next: () => {
        this.messageService.add({
          severity: 'success',
          summary: '重設成功',
          detail: `使用者「${user.userName}」的密碼已重設為系統預設密碼。`,
        });
        // Refresh so the updated 密碼更新時間 shows.
        this.load(user.userId);
      },
      error: (error: HttpErrorResponse) => {
        this.messageService.add({
          severity: 'error',
          summary: '重設失敗',
          detail: error.error?.detail ?? '無法重設密碼。',
        });
      },
    });
  }
}
