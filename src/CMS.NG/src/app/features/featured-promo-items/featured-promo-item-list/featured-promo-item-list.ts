import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { TooltipModule } from 'primeng/tooltip';

import { FeaturedPromoItem } from '@core/models/featured-promo-item.model';
import { TrainingCenterLookup } from '@core/models/training-center-lookup.model';
import { FeaturedPromoItemService } from '@core/services/featured-promo-item.service';
import { LookupService } from '@core/services/lookup.service';
import { toIso, fromIso } from '@core/utils/date.util';
import { FeaturedPromoItemForm, PromoSeed } from '../featured-promo-item-form/featured-promo-item-form';

const TC_KEY = 'featured-promo-item-tc';
const WEEK_KEY = 'featured-promo-item-week';

/** Sunday-indexed weekday characters, matching JS Date.getDay() (0 = 日 … 6 = 六). */
const WEEKDAY = ['日', '一', '二', '三', '四', '五', '六'];

/** The three fixed slots per day. */
const SLOTS = [1, 2, 3];

interface WeekDay {
  iso: string;
  label: string;
}

/** The cell currently being edited (existing row, new, or pasted). */
interface EditingCell {
  scheduleOn: string;
  slot: number;
  item: FeaturedPromoItem | null;
  seed: PromoSeed | null;
}

@Component({
  selector: 'app-featured-promo-item-list',
  imports: [ButtonModule, TooltipModule, FeaturedPromoItemForm],
  templateUrl: './featured-promo-item-list.html',
  styleUrl: './featured-promo-item-list.scss',
})
export class FeaturedPromoItemList implements OnInit {
  private readonly service = inject(FeaturedPromoItemService);
  private readonly lookupService = inject(LookupService);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly messageService = inject(MessageService);

  protected readonly slots = SLOTS;

  protected readonly trainingCenters = signal<TrainingCenterLookup[]>([]);
  protected readonly activeTcPkid = signal<number | null>(this.readTc());
  protected readonly weekStart = signal<Date>(this.readWeekStart());
  protected readonly items = signal<FeaturedPromoItem[]>([]);
  protected readonly loading = signal(false);

  protected readonly editing = signal<EditingCell | null>(null);
  protected readonly clipboard = signal<PromoSeed | null>(null);

  /** The seven Monday–Sunday cells of the active week. */
  protected readonly weekDays = computed<WeekDay[]>(() => {
    const start = this.weekStart();
    return Array.from({ length: 7 }, (_, offset) => {
      const date = new Date(start.getFullYear(), start.getMonth(), start.getDate() + offset);
      return {
        iso: toIso(date),
        label: `${date.getMonth() + 1}/${date.getDate()} (${WEEKDAY[date.getDay()]})`,
      };
    });
  });

  protected readonly weekRangeLabel = computed(() => {
    const days = this.weekDays();
    const first = fromIso(days[0].iso);
    const last = fromIso(days[6].iso);
    return `${first.getMonth() + 1}/${first.getDate()} -- ${last.getMonth() + 1}/${last.getDate()}`;
  });

  ngOnInit(): void {
    this.lookupService.getTrainingCenters().subscribe((centers) => {
      this.trainingCenters.set(centers);
      if (this.activeTcPkid() == null && centers.length) {
        this.activeTcPkid.set(centers[0].pkid);
        this.writeTc();
      }
      this.load();
    });
  }

  protected load(): void {
    const tcPkid = this.activeTcPkid();
    if (tcPkid == null) {
      this.items.set([]);
      return;
    }
    const days = this.weekDays();
    this.loading.set(true);
    this.service
      .query({
        trainingCenterPkid: tcPkid,
        scheduleOnFrom: days[0].iso,
        scheduleOnTo: days[6].iso,
      })
      .subscribe({
        next: (items) => {
          this.items.set(items);
          this.loading.set(false);
        },
        error: () => {
          this.loading.set(false);
          this.messageService.add({
            severity: 'error',
            summary: '載入失敗',
            detail: '無法取得上稿資料。',
          });
        },
      });
  }

  // ---------- tabs & week navigation ----------

  protected selectTrainingCenter(pkid: number): void {
    if (this.activeTcPkid() === pkid) {
      return;
    }
    this.activeTcPkid.set(pkid);
    this.writeTc();
    this.editing.set(null);
    this.load();
  }

  protected prevWeek(): void {
    this.shiftWeek(-7);
  }

  protected nextWeek(): void {
    this.shiftWeek(7);
  }

  private shiftWeek(days: number): void {
    const start = this.weekStart();
    this.weekStart.set(new Date(start.getFullYear(), start.getMonth(), start.getDate() + days));
    this.writeWeek();
    this.editing.set(null);
    this.load();
  }

  // ---------- grid lookups ----------

  protected itemAt(dayIso: string, slot: number): FeaturedPromoItem | undefined {
    return this.items().find((i) => i.scheduleOn === dayIso && i.slot === slot);
  }

  protected isEditingCell(dayIso: string, slot: number): boolean {
    const cell = this.editing();
    return !!cell && cell.scheduleOn === dayIso && cell.slot === slot;
  }

  // ---------- row actions ----------

  protected startEdit(item: FeaturedPromoItem): void {
    this.editing.set({ scheduleOn: item.scheduleOn, slot: item.slot, item, seed: null });
  }

  protected startNew(dayIso: string, slot: number): void {
    this.editing.set({ scheduleOn: dayIso, slot, item: null, seed: null });
  }

  protected startPaste(dayIso: string, slot: number): void {
    const seed = this.clipboard();
    if (!seed) {
      return;
    }
    this.editing.set({ scheduleOn: dayIso, slot, item: null, seed });
  }

  protected copy(item: FeaturedPromoItem): void {
    this.clipboard.set({
      promotionPkid: item.promotionPkid,
      promoCode: item.promoCode,
      topic: item.topic,
      description: item.description,
    });
    this.messageService.add({
      severity: 'info',
      summary: '已複製',
      detail: `已複製「${item.promoCode}」，可於空白時段貼上。`,
    });
  }

  protected moveUp(item: FeaturedPromoItem): void {
    this.move(item, -1);
  }

  protected moveDown(item: FeaturedPromoItem): void {
    this.move(item, 1);
  }

  private move(item: FeaturedPromoItem, direction: number): void {
    this.service.move(item.pkid, direction).subscribe({
      next: () => {
        this.editing.set(null);
        this.load();
      },
      error: (error: HttpErrorResponse) => {
        this.messageService.add({
          severity: 'error',
          summary: '移動失敗',
          detail: error.error?.detail ?? '無法調整時段。',
        });
      },
    });
  }

  protected confirmDelete(item: FeaturedPromoItem): void {
    this.confirmationService.confirm({
      header: '刪除上稿',
      message: `確定要刪除「${item.promoCode}」？`,
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: '刪除',
      rejectLabel: '取消',
      acceptButtonStyleClass: 'p-button-danger',
      accept: () => this.delete(item),
    });
  }

  private delete(item: FeaturedPromoItem): void {
    this.service.delete(item.pkid).subscribe({
      next: () => {
        this.messageService.add({
          severity: 'success',
          summary: '刪除成功',
          detail: `「${item.promoCode}」已刪除。`,
        });
        this.load();
      },
      error: (error: HttpErrorResponse) => {
        this.messageService.add({
          severity: 'error',
          summary: '刪除失敗',
          detail: error.error?.detail ?? '無法刪除此上稿。',
        });
      },
    });
  }

  // ---------- form events ----------

  protected onSaved(): void {
    this.editing.set(null);
    this.messageService.add({ severity: 'success', summary: '儲存成功', detail: '上稿資料已儲存。' });
    this.load();
  }

  protected onCancelled(): void {
    this.editing.set(null);
  }

  // ---------- session storage ----------

  /** Monday (local midnight) of the week containing the given date. */
  private mondayOf(date: Date): Date {
    const day = date.getDay();
    const diff = day === 0 ? -6 : 1 - day;
    return new Date(date.getFullYear(), date.getMonth(), date.getDate() + diff);
  }

  private readTc(): number | null {
    const raw = sessionStorage.getItem(TC_KEY);
    return raw ? Number(raw) : null;
  }

  private writeTc(): void {
    const pkid = this.activeTcPkid();
    if (pkid != null) {
      sessionStorage.setItem(TC_KEY, String(pkid));
    }
  }

  private readWeekStart(): Date {
    const raw = sessionStorage.getItem(WEEK_KEY);
    return this.mondayOf(raw ? fromIso(raw) : new Date());
  }

  private writeWeek(): void {
    sessionStorage.setItem(WEEK_KEY, toIso(this.weekStart()));
  }
}
