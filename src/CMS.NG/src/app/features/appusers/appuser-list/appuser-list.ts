import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TableModule, TableLazyLoadEvent } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DrawerModule } from 'primeng/drawer';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { ConfirmationService, MessageService } from 'primeng/api';
import { HttpErrorResponse } from '@angular/common/http';

import { AppUser, AppUserQuery } from '@core/models/app-user.model';
import { AppUserService } from '@core/services/app-user.service';

const FILTERS_KEY = 'appuser-list-filters';
const SORT_KEY = 'appuser-list-sort';
const PAGE_KEY = 'appuser-list-page';

interface SortState {
  field: string;
  order: number;
}

interface PageState {
  first: number;
  rows: number;
}

/** Tri-state options for the IsActive filter. */
interface ActiveOption {
  label: string;
  value: boolean | null;
}

@Component({
  selector: 'app-appuser-list',
  imports: [
    FormsModule,
    TableModule,
    ButtonModule,
    DrawerModule,
    InputTextModule,
    SelectModule,
    TagModule,
    TooltipModule,
  ],
  templateUrl: './appuser-list.html',
  styleUrl: './appuser-list.scss',
})
export class AppUserList implements OnInit {
  private readonly service = inject(AppUserService);
  private readonly router = inject(Router);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly messageService = inject(MessageService);

  protected readonly users = signal<AppUser[]>([]);
  protected readonly loading = signal(false);
  protected readonly filterVisible = signal(false);

  protected readonly activeOptions: ActiveOption[] = [
    { label: '全部', value: null },
    { label: '啟用', value: true },
    { label: '停用', value: false },
  ];

  /** Filters bound to the drawer; only applied to the table on 查詢. */
  protected filters: AppUserQuery = this.readFilters();

  protected readonly sort = signal<SortState>(this.readSort());
  protected readonly page = signal<PageState>(this.readPage());

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.service.query(this.filters).subscribe({
      next: (users) => {
        this.users.set(users);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '載入失敗',
          detail: '無法取得使用者清單。',
        });
      },
    });
  }

  protected get hasActiveFilters(): boolean {
    return !!this.filters.keyword || this.filters.isActive != null;
  }

  protected applyFilters(): void {
    this.writeFilters();
    this.page.update((p) => ({ ...p, first: 0 }));
    this.writePage();
    this.filterVisible.set(false);
    this.load();
  }

  protected clearFilters(): void {
    this.filters = { keyword: null, isActive: null };
    this.applyFilters();
  }

  protected onSort(event: { field?: string | string[] | null; order?: number | null }): void {
    const field = Array.isArray(event.field) ? event.field[0] : event.field;
    this.sort.set({ field: field ?? 'userId', order: event.order ?? 1 });
    sessionStorage.setItem(SORT_KEY, JSON.stringify(this.sort()));
  }

  protected onPage(event: TableLazyLoadEvent): void {
    this.page.set({ first: event.first ?? 0, rows: event.rows ?? 20 });
    this.writePage();
  }

  protected view(user: AppUser): void {
    this.router.navigate(['/appusers', user.userId]);
  }

  protected edit(user: AppUser): void {
    this.router.navigate(['/appusers', user.userId, 'edit']);
  }

  protected add(): void {
    this.router.navigate(['/appusers/new']);
  }

  protected confirmDelete(user: AppUser): void {
    this.confirmationService.confirm({
      header: '刪除使用者',
      message: `確定要刪除使用者 <b>${user.userId}</b>「${user.userName}」？`,
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: '刪除',
      rejectLabel: '取消',
      acceptButtonStyleClass: 'p-button-danger',
      accept: () => this.delete(user),
    });
  }

  private delete(user: AppUser): void {
    this.service.delete(user.userId).subscribe({
      next: () => {
        this.messageService.add({
          severity: 'success',
          summary: '刪除成功',
          detail: `使用者「${user.userName}」已刪除。`,
        });
        this.load();
      },
      error: (error: HttpErrorResponse) => {
        this.messageService.add({
          severity: 'error',
          summary: '刪除失敗',
          detail: error.error?.detail ?? '無法刪除此使用者。',
        });
      },
    });
  }

  // ---------- session storage ----------

  private readFilters(): AppUserQuery {
    const raw = sessionStorage.getItem(FILTERS_KEY);
    if (!raw) {
      return { keyword: null, isActive: null };
    }
    try {
      return JSON.parse(raw) as AppUserQuery;
    } catch {
      return { keyword: null, isActive: null };
    }
  }

  private writeFilters(): void {
    sessionStorage.setItem(FILTERS_KEY, JSON.stringify(this.filters));
  }

  private readSort(): SortState {
    const raw = sessionStorage.getItem(SORT_KEY);
    if (!raw) {
      return { field: 'userId', order: 1 };
    }
    try {
      return JSON.parse(raw) as SortState;
    } catch {
      return { field: 'userId', order: 1 };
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
