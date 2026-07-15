import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TableModule, TableLazyLoadEvent } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DrawerModule } from 'primeng/drawer';
import { InputTextModule } from 'primeng/inputtext';
import { TooltipModule } from 'primeng/tooltip';
import { ConfirmationService, MessageService } from 'primeng/api';
import { HttpErrorResponse } from '@angular/common/http';

import { Partner, PartnerQuery } from '@core/models/partner.model';
import { PartnerService } from '@core/services/partner.service';

const FILTERS_KEY = 'partner-list-filters';
const SORT_KEY = 'partner-list-sort';
const PAGE_KEY = 'partner-list-page';

interface SortState {
  field: string;
  order: number;
}

interface PageState {
  first: number;
  rows: number;
}

@Component({
  selector: 'app-partner-list',
  imports: [FormsModule, TableModule, ButtonModule, DrawerModule, InputTextModule, TooltipModule],
  templateUrl: './partner-list.html',
  styleUrl: './partner-list.scss',
})
export class PartnerList implements OnInit {
  private readonly service = inject(PartnerService);
  private readonly router = inject(Router);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly messageService = inject(MessageService);

  protected readonly partners = signal<Partner[]>([]);
  protected readonly loading = signal(false);
  protected readonly filterVisible = signal(false);

  /** Filters bound to the drawer; only applied to the table on 查詢. */
  protected filters: PartnerQuery = this.readFilters();

  protected readonly sort = signal<SortState>(this.readSort());
  protected readonly page = signal<PageState>(this.readPage());

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.service.query(this.filters).subscribe({
      next: (partners) => {
        this.partners.set(partners);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '載入失敗',
          detail: '無法取得合作廠商清單。',
        });
      },
    });
  }

  protected get hasActiveFilters(): boolean {
    return !!this.filters.keyword;
  }

  protected applyFilters(): void {
    this.writeFilters();
    this.page.update((p) => ({ ...p, first: 0 }));
    this.writePage();
    this.filterVisible.set(false);
    this.load();
  }

  protected clearFilters(): void {
    this.filters = { keyword: null };
    this.applyFilters();
  }

  protected onSort(event: { field?: string | string[] | null; order?: number | null }): void {
    const field = Array.isArray(event.field) ? event.field[0] : event.field;
    this.sort.set({ field: field ?? 'displayOrder', order: event.order ?? 1 });
    sessionStorage.setItem(SORT_KEY, JSON.stringify(this.sort()));
  }

  protected onPage(event: TableLazyLoadEvent): void {
    this.page.set({ first: event.first ?? 0, rows: event.rows ?? 20 });
    this.writePage();
  }

  protected view(partner: Partner): void {
    this.router.navigate(['/partners', partner.pkid]);
  }

  protected edit(partner: Partner): void {
    this.router.navigate(['/partners', partner.pkid, 'edit']);
  }

  protected add(): void {
    this.router.navigate(['/partners/new']);
  }

  protected confirmDelete(partner: Partner): void {
    this.confirmationService.confirm({
      header: '刪除合作廠商',
      message: `確定要刪除主代碼 <b>${partner.pkid}</b>「${partner.name}」？`,
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: '刪除',
      rejectLabel: '取消',
      acceptButtonStyleClass: 'p-button-danger',
      accept: () => this.delete(partner),
    });
  }

  private delete(partner: Partner): void {
    this.service.delete(partner.pkid).subscribe({
      next: () => {
        this.messageService.add({
          severity: 'success',
          summary: '刪除成功',
          detail: `合作廠商「${partner.name}」已刪除。`,
        });
        this.load();
      },
      error: (error: HttpErrorResponse) => {
        this.messageService.add({
          severity: 'error',
          summary: '刪除失敗',
          detail: error.error?.detail ?? '無法刪除此合作廠商。',
        });
      },
    });
  }

  // ---------- session storage ----------

  private readFilters(): PartnerQuery {
    const raw = sessionStorage.getItem(FILTERS_KEY);
    if (!raw) {
      return { keyword: null };
    }
    try {
      return JSON.parse(raw) as PartnerQuery;
    } catch {
      return { keyword: null };
    }
  }

  private writeFilters(): void {
    sessionStorage.setItem(FILTERS_KEY, JSON.stringify(this.filters));
  }

  private readSort(): SortState {
    const raw = sessionStorage.getItem(SORT_KEY);
    if (!raw) {
      return { field: 'displayOrder', order: 1 };
    }
    try {
      return JSON.parse(raw) as SortState;
    } catch {
      return { field: 'displayOrder', order: 1 };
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
