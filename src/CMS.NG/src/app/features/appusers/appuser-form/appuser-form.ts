import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { forkJoin, of } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { CheckboxModule } from 'primeng/checkbox';
import { MultiSelectModule } from 'primeng/multiselect';
import { ConfirmationService, MessageService } from 'primeng/api';

import { AppUser, AppUserRequest } from '@core/models/app-user.model';
import { AppRoleLookup } from '@core/models/app-role-lookup.model';
import { AppUserService } from '@core/services/app-user.service';
import { AuthService } from '@core/services/auth.service';
import { LookupService } from '@core/services/lookup.service';
import { RowAuditBadge } from '@app/shared/components/row-audit-badge/row-audit-badge';

@Component({
  selector: 'app-appuser-form',
  imports: [
    ReactiveFormsModule,
    ButtonModule,
    InputTextModule,
    CheckboxModule,
    MultiSelectModule,
    RowAuditBadge,
  ],
  templateUrl: './appuser-form.html',
  styleUrl: './appuser-form.scss',
})
export class AppUserForm implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly service = inject(AppUserService);
  private readonly lookupService = inject(LookupService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly messageService = inject(MessageService);

  /** Present only on the edit route; absent means "add". */
  readonly id = input<string | undefined>(undefined);

  protected readonly isEdit = computed(() => !!this.id());
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly resettingPassword = signal(false);
  protected readonly roles = signal<AppRoleLookup[]>([]);

  /** The record's surrogate pkid (loaded in edit mode) — keys its Row Audit history. */
  protected readonly pkid = signal<number | null>(null);

  /** Reset-to-default is an Admin-only action; the button is hidden for everyone else. */
  protected readonly isAdmin = this.auth.isAdmin;

  protected readonly form = this.fb.nonNullable.group({
    userId: ['', [Validators.required, Validators.maxLength(200)]],
    userName: ['', [Validators.required, Validators.maxLength(200)]],
    isActive: [true],
    roles: this.fb.nonNullable.control<string[]>([]),
  });

  ngOnInit(): void {
    this.loading.set(true);
    const userId = this.id();

    forkJoin({
      roles: this.lookupService.getAppRoles(),
      user: userId ? this.service.getById(userId) : of(null),
    }).subscribe({
      next: ({ roles, user }) => {
        this.roles.set(roles);
        if (user) {
          this.pkid.set(user.pkid);
          this.patch(user);
          // UserId is the PK — immutable once the row exists.
          this.form.controls.userId.disable();
        }
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '載入失敗',
          detail: '無法取得表單資料。',
        });
        this.router.navigate(['/appusers']);
      },
    });
  }

  private patch(user: AppUser): void {
    this.form.patchValue({
      userId: user.userId,
      userName: user.userName,
      isActive: user.isActive,
      roles: user.roles.map((r) => r.roleId),
    });
  }

  protected isInvalid(controlName: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[controlName];
    return control.invalid && (control.dirty || control.touched);
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    // getRawValue() so the disabled userId is still sent on edit.
    const value = this.form.getRawValue();
    const request: AppUserRequest = {
      userId: value.userId.trim(),
      userName: value.userName.trim(),
      isActive: value.isActive,
      roles: value.roles,
    };

    this.saving.set(true);
    const save$ = this.isEdit() ? this.service.update(request) : this.service.create(request);

    save$.subscribe({
      next: (user) => {
        this.saving.set(false);
        this.messageService.add({
          severity: 'success',
          summary: this.isEdit() ? '更新成功' : '新增成功',
          detail: `使用者「${user.userName}」已儲存。`,
        });
        this.router.navigate(['/appusers']);
      },
      error: (error: HttpErrorResponse) => {
        this.saving.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '儲存失敗',
          detail: error.error?.detail ?? '無法儲存使用者資料。',
        });
      },
    });
  }

  /**
   * Reset the edited user's password back to the system default. Admin-only (the backend enforces
   * the role too, returning 403 otherwise). Only the UserId is sent — no password or hash leaves
   * the client. Confirmed first because it silently invalidates the user's current password.
   */
  protected confirmResetPassword(): void {
    const userId = this.id();
    const userName = this.form.controls.userName.value;
    if (!userId) {
      return;
    }

    this.confirmationService.confirm({
      header: '重設密碼',
      message: `確定要將使用者「${userName}」的密碼重設為系統預設密碼？`,
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: '重設',
      rejectLabel: '取消',
      accept: () => this.resetPassword(userId, userName),
    });
  }

  private resetPassword(userId: string, userName: string): void {
    this.resettingPassword.set(true);
    this.service.resetPassword(userId).subscribe({
      next: () => {
        this.resettingPassword.set(false);
        this.messageService.add({
          severity: 'success',
          summary: '重設成功',
          detail: `使用者「${userName}」的密碼已重設為系統預設密碼。`,
        });
      },
      error: (error: HttpErrorResponse) => {
        this.resettingPassword.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '重設失敗',
          detail: error.error?.detail ?? '無法重設密碼。',
        });
      },
    });
  }

  protected cancel(): void {
    this.router.navigate(['/appusers']);
  }
}
