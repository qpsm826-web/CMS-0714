import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { forkJoin, of } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { MultiSelectModule } from 'primeng/multiselect';
import { MessageService } from 'primeng/api';

import { AppRole, AppRoleRequest } from '@core/models/app-role.model';
import { AppUserLookup } from '@core/models/app-user-lookup.model';
import { AppRoleService } from '@core/services/app-role.service';
import { LookupService } from '@core/services/lookup.service';
import { RowAuditBadge } from '@app/shared/components/row-audit-badge/row-audit-badge';

@Component({
  selector: 'app-approle-form',
  imports: [
    ReactiveFormsModule,
    ButtonModule,
    InputTextModule,
    InputNumberModule,
    MultiSelectModule,
    RowAuditBadge,
  ],
  templateUrl: './approle-form.html',
  styleUrl: './approle-form.scss',
})
export class AppRoleForm implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly service = inject(AppRoleService);
  private readonly lookupService = inject(LookupService);
  private readonly router = inject(Router);
  private readonly messageService = inject(MessageService);

  /** Present only on the edit route; absent means "add". */
  readonly id = input<string | undefined>(undefined);

  protected readonly isEdit = computed(() => !!this.id());
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly users = signal<AppUserLookup[]>([]);

  /** The record's surrogate pkid (loaded in edit mode) — keys its Row Audit history. */
  protected readonly pkid = signal<number | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    roleId: ['', [Validators.required, Validators.maxLength(200)]],
    roleName: ['', [Validators.required, Validators.maxLength(200)]],
    permissionLevel: [100, [Validators.required, Validators.min(0)]],
    description: this.fb.control<string | null>(null, [Validators.maxLength(400)]),
    users: this.fb.nonNullable.control<string[]>([]),
  });

  ngOnInit(): void {
    this.loading.set(true);
    const roleId = this.id();

    forkJoin({
      users: this.lookupService.getAppUsers(),
      role: roleId ? this.service.getById(roleId) : of(null),
    }).subscribe({
      next: ({ users, role }) => {
        this.users.set(users);
        if (role) {
          this.pkid.set(role.pkid);
          this.patch(role);
          // RoleId is the PK — immutable once the row exists.
          this.form.controls.roleId.disable();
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
        this.router.navigate(['/approles']);
      },
    });
  }

  private patch(role: AppRole): void {
    this.form.patchValue({
      roleId: role.roleId,
      roleName: role.roleName,
      permissionLevel: role.permissionLevel,
      description: role.description,
      users: role.users.map((u) => u.userId),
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

    // getRawValue() so the disabled roleId is still sent on edit.
    const value = this.form.getRawValue();
    const request: AppRoleRequest = {
      roleId: value.roleId.trim(),
      roleName: value.roleName.trim(),
      permissionLevel: value.permissionLevel,
      description: value.description?.trim() || null,
      users: value.users,
    };

    this.saving.set(true);
    const save$ = this.isEdit() ? this.service.update(request) : this.service.create(request);

    save$.subscribe({
      next: (role) => {
        this.saving.set(false);
        this.messageService.add({
          severity: 'success',
          summary: this.isEdit() ? '更新成功' : '新增成功',
          detail: `角色「${role.roleName}」已儲存。`,
        });
        this.router.navigate(['/approles']);
      },
      error: (error: HttpErrorResponse) => {
        this.saving.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '儲存失敗',
          detail: error.error?.detail ?? '無法儲存角色資料。',
        });
      },
    });
  }

  protected cancel(): void {
    this.router.navigate(['/approles']);
  }
}
