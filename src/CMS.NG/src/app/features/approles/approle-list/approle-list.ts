import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TableModule, TableLazyLoadEvent } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DrawerModule } from 'primeng/drawer';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { TooltipModule } from 'primeng/tooltip';
import { ConfirmationService, MessageService } from 'primeng/api';
import { HttpErrorResponse } from '@angular/common/http';

import { AppRole, AppRoleQuery } from '@core/models/app-role.model';
import { AppRoleService } from '@core/services/app-role.service';

const FILTERS_KEY = 'approle-list-filters';
const SORT_KEY = 'approle-list-sort';
const PAGE_KEY = 'approle-list-page';

interface SortState {
  field: string;
  order: number;
}

interface PageState {
  first: number;
  rows: number;
}

@Component({
  selector: 'app-approle-list',
  imports: [
    FormsModule,
    TableModule,
    ButtonModule,
    DrawerModule,
    InputTextModule,
    InputNumberModule,
    TooltipModule,
  ],
  templateUrl: './approle-list.html',
  styleUrl: './approle-list.scss',
})
export class AppRoleList implements OnInit {
  private readonly service = inject(AppRoleService);
  private readonly router = inject(Router);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly messageService = inject(MessageService);

  protected readonly roles = signal<AppRole[]>([]);
  protected readonly loading = signal(false);
  protected readonly filterVisible = signal(false);

  /** Filters bound to the drawer; only applied to the table on 查詢. */
  protected filters: AppRoleQuery = this.readFilters();

  protected readonly sort = signal<SortState>(this.readSort());
  protected readonly page = signal<PageState>(this.readPage());

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.service.query(this.filters).subscribe({
      next: (roles) => {
        this.roles.set(roles);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '載入失敗',
          detail: '無法取得角色清單。',
        });
      },
    });
  }

  protected get hasActiveFilters(): boolean {
    return (
      !!this.filters.keyword ||
      this.filters.permissionLevelFrom != null ||
      this.filters.permissionLevelTo != null
    );
  }

  protected applyFilters(): void {
    this.writeFilters();
    this.page.update((p) => ({ ...p, first: 0 }));
    this.writePage();
    this.filterVisible.set(false);
    this.load();
  }

  protected clearFilters(): void {
    this.filters = { keyword: null, permissionLevelFrom: null, permissionLevelTo: null };
    this.applyFilters();
  }

  protected onSort(event: { field?: string | string[] | null; order?: number | null }): void {
    const field = Array.isArray(event.field) ? event.field[0] : event.field;
    this.sort.set({ field: field ?? 'permissionLevel', order: event.order ?? 1 });
    sessionStorage.setItem(SORT_KEY, JSON.stringify(this.sort()));
  }

  protected onPage(event: TableLazyLoadEvent): void {
    this.page.set({ first: event.first ?? 0, rows: event.rows ?? 20 });
    this.writePage();
  }

  protected view(role: AppRole): void {
    this.router.navigate(['/approles', role.roleId]);
  }

  protected edit(role: AppRole): void {
    this.router.navigate(['/approles', role.roleId, 'edit']);
  }

  protected add(): void {
    this.router.navigate(['/approles/new']);
  }

  protected confirmDelete(role: AppRole): void {
    this.confirmationService.confirm({
      header: '刪除角色',
      message: `確定要刪除角色「${role.roleName}」？`,
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: '刪除',
      rejectLabel: '取消',
      acceptButtonStyleClass: 'p-button-danger',
      accept: () => this.delete(role),
    });
  }

  private delete(role: AppRole): void {
    this.service.delete(role.roleId).subscribe({
      next: () => {
        this.messageService.add({
          severity: 'success',
          summary: '刪除成功',
          detail: `角色「${role.roleName}」已刪除。`,
        });
        this.load();
      },
      error: (error: HttpErrorResponse) => {
        this.messageService.add({
          severity: 'error',
          summary: '刪除失敗',
          detail: error.error?.detail ?? '無法刪除此角色。',
        });
      },
    });
  }

  // ---------- session storage ----------

  private readFilters(): AppRoleQuery {
    const raw = sessionStorage.getItem(FILTERS_KEY);
    if (!raw) {
      return { keyword: null, permissionLevelFrom: null, permissionLevelTo: null };
    }
    try {
      return JSON.parse(raw) as AppRoleQuery;
    } catch {
      return { keyword: null, permissionLevelFrom: null, permissionLevelTo: null };
    }
  }

  private writeFilters(): void {
    sessionStorage.setItem(FILTERS_KEY, JSON.stringify(this.filters));
  }

  private readSort(): SortState {
    const raw = sessionStorage.getItem(SORT_KEY);
    if (!raw) {
      return { field: 'permissionLevel', order: 1 };
    }
    try {
      return JSON.parse(raw) as SortState;
    } catch {
      return { field: 'permissionLevel', order: 1 };
    }
  }

  private readPage(): PageState {
    const raw = sessionStorage.getItem(PAGE_KEY);
    if (!raw) {
      return { first: 0, rows: 20 };
    }
    try {
      return JSON.parse(raw) as PageState;
    } catch {
      return { first: 0, rows: 20 };
    }
  }

  private writePage(): void {
    sessionStorage.setItem(PAGE_KEY, JSON.stringify(this.page()));
  }
}
