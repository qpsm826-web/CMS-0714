import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { ChipModule } from 'primeng/chip';
import { MessageService } from 'primeng/api';

import { AuthService } from '@core/services/auth.service';
import {
  PASSWORD_COMPLEXITY_MESSAGE,
  passwordComplexityValidator,
  passwordsMatchValidator,
} from '@core/utils/password.util';

/**
 * "My Profile" page for the signed-in user. UserId and roles are read-only (roles come from the
 * JWT); only UserName is editable. Saving renames the current user via AuthService, which refreshes
 * the name shown in the app shell and session storage.
 */
@Component({
  selector: 'app-profile',
  imports: [ReactiveFormsModule, ButtonModule, InputTextModule, ChipModule],
  templateUrl: './profile.html',
  styleUrl: './profile.scss',
})
export class Profile {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly messageService = inject(MessageService);

  protected readonly userId = this.auth.userId;
  protected readonly roles = this.auth.roles;
  protected readonly saving = signal(false);
  protected readonly changingPassword = signal(false);

  /** Shown under the new-password field when it fails the complexity policy. */
  protected readonly complexityMessage = PASSWORD_COMPLEXITY_MESSAGE;

  protected readonly form = this.fb.nonNullable.group({
    userName: [this.auth.userName() ?? '', [Validators.required, Validators.maxLength(200)]],
  });

  protected readonly passwordForm = this.fb.nonNullable.group(
    {
      currentPassword: ['', [Validators.required]],
      newPassword: ['', [Validators.required, passwordComplexityValidator]],
      confirmPassword: ['', [Validators.required]],
    },
    { validators: passwordsMatchValidator },
  );

  protected isInvalid(): boolean {
    const control = this.form.controls.userName;
    return control.invalid && (control.dirty || control.touched);
  }

  protected save(): void {
    // Trim so a whitespace-only name is rejected here too, mirroring the backend.
    const userName = this.form.controls.userName.value.trim();
    this.form.controls.userName.setValue(userName);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.auth.updateProfile(userName).subscribe({
      next: (profile) => {
        this.saving.set(false);
        this.messageService.add({
          severity: 'success',
          summary: '更新成功',
          detail: `使用者名稱已更新為「${profile.userName}」。`,
        });
      },
      error: (error: HttpErrorResponse) => {
        this.saving.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '更新失敗',
          detail: error.error?.detail ?? '無法更新使用者名稱。',
        });
      },
    });
  }

  /** True once the new-password field is non-empty but fails the complexity policy. */
  protected newPasswordComplexityError(): boolean {
    const control = this.passwordForm.controls.newPassword;
    return control.hasError('complexity') && (control.dirty || control.touched);
  }

  /** True once both password fields are filled but do not match. */
  protected passwordMismatchError(): boolean {
    const control = this.passwordForm.controls.confirmPassword;
    return this.passwordForm.hasError('mismatch') && (control.dirty || control.touched);
  }

  protected changePassword(): void {
    if (this.passwordForm.invalid) {
      this.passwordForm.markAllAsTouched();
      return;
    }

    const { currentPassword, newPassword, confirmPassword } = this.passwordForm.getRawValue();
    this.changingPassword.set(true);
    this.auth.changePassword({ currentPassword, newPassword, confirmPassword }).subscribe({
      next: () => {
        this.changingPassword.set(false);
        this.passwordForm.reset();
        this.messageService.add({
          severity: 'success',
          summary: '密碼已更新',
          detail: '密碼已成功變更。',
        });
      },
      error: (error: HttpErrorResponse) => {
        this.changingPassword.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '變更失敗',
          detail: error.error?.detail ?? '無法變更密碼。',
        });
      },
    });
  }
}
