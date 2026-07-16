import { Component, OnInit, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { MessageService } from 'primeng/api';

import {
  FeaturedPromoItem,
  FeaturedPromoItemRequest,
} from '@core/models/featured-promo-item.model';
import { PromotionLookup } from '@core/models/promotion-lookup.model';
import { FeaturedPromoItemService } from '@core/services/featured-promo-item.service';
import { LookupService } from '@core/services/lookup.service';

/** Values carried by a Copy → Paste. */
export interface PromoSeed {
  promotionPkid: number;
  promoCode: string;
  topic: string;
  description: string;
}

/**
 * Inline editor for a single promo cell. Renders in place of a grid row. The PromoCode is typed
 * free-form, looked up against Promotion2 (on blur and again before save) to resolve
 * Promotion_pkid; Topic/Description are editable and prefilled from the promotion when left blank.
 */
@Component({
  selector: 'app-featured-promo-item-form',
  imports: [ReactiveFormsModule, ButtonModule, InputTextModule],
  templateUrl: './featured-promo-item-form.html',
  styleUrl: './featured-promo-item-form.scss',
})
export class FeaturedPromoItemForm implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly service = inject(FeaturedPromoItemService);
  private readonly lookupService = inject(LookupService);
  private readonly messageService = inject(MessageService);

  /** The cell coordinates this editor writes to. */
  readonly scheduleOn = input.required<string>();
  readonly trainingCenterPkid = input.required<number>();
  readonly slot = input.required<number>();

  /** Existing row when editing; null when adding into an empty cell. */
  readonly item = input<FeaturedPromoItem | null>(null);
  /** Copied values when the cell was reached via Paste; null otherwise. */
  readonly seed = input<PromoSeed | null>(null);

  readonly saved = output<FeaturedPromoItem>();
  readonly cancelled = output<void>();

  protected readonly saving = signal(false);

  /** Promotion_pkid resolved from the current PromoCode, and the code it was resolved for. */
  protected readonly resolvedPromotionPkid = signal<number | null>(null);
  private resolvedForCode = '';

  protected readonly form = this.fb.nonNullable.group({
    promoCode: ['', [Validators.required, Validators.maxLength(30)]],
    topic: ['', [Validators.required, Validators.maxLength(100)]],
    description: ['', [Validators.required, Validators.maxLength(300)]],
  });

  ngOnInit(): void {
    const existing = this.item();
    const seed = this.seed();
    if (existing) {
      this.form.setValue({
        promoCode: existing.promoCode,
        topic: existing.topic,
        description: existing.description,
      });
      this.resolvedPromotionPkid.set(existing.promotionPkid);
      this.resolvedForCode = existing.promoCode;
    } else if (seed) {
      this.form.setValue({
        promoCode: seed.promoCode,
        topic: seed.topic,
        description: seed.description,
      });
      this.resolvedPromotionPkid.set(seed.promotionPkid);
      this.resolvedForCode = seed.promoCode;
    }
  }

  protected isInvalid(controlName: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[controlName];
    return control.invalid && (control.dirty || control.touched);
  }

  /** Resolve the typed PromoCode to a Promotion_pkid; prefills empty Topic/Description. */
  protected lookupPromoCode(): void {
    const code = this.form.controls.promoCode.value.trim();
    if (!code) {
      this.resolvedPromotionPkid.set(null);
      this.resolvedForCode = '';
      return;
    }
    if (this.resolvedForCode === code && this.resolvedPromotionPkid() != null) {
      return;
    }
    this.lookupService.getPromotionByCode(code).subscribe({
      next: (promotion) => this.applyResolved(promotion),
      error: () => {
        this.resolvedPromotionPkid.set(null);
        this.resolvedForCode = code;
        this.messageService.add({
          severity: 'warn',
          summary: '查無 PromoCode',
          detail: `找不到活動代碼「${code}」。`,
        });
      },
    });
  }

  private applyResolved(promotion: PromotionLookup): void {
    this.resolvedPromotionPkid.set(promotion.pkid);
    this.resolvedForCode = promotion.promoCode;
    if (!this.form.controls.topic.value.trim()) {
      this.form.controls.topic.setValue(promotion.topic);
    }
    if (!this.form.controls.description.value.trim()) {
      this.form.controls.description.setValue(promotion.description);
    }
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    // Block re-entry: a second click while a save (or its PromoCode lookup) is in flight would
    // resolve and create a second row for the same slot.
    if (this.saving()) {
      return;
    }

    const code = this.form.controls.promoCode.value.trim();
    if (this.resolvedPromotionPkid() != null && this.resolvedForCode === code) {
      this.persist(this.resolvedPromotionPkid()!);
      return;
    }

    // The typed code hasn't been resolved yet — resolve it, then save on success. Set the guard
    // now so the button is disabled during the async lookup, not only once persist() runs.
    this.saving.set(true);
    this.lookupService.getPromotionByCode(code).subscribe({
      next: (promotion) => {
        this.applyResolved(promotion);
        this.persist(promotion.pkid);
      },
      error: () => {
        this.saving.set(false);
        this.resolvedPromotionPkid.set(null);
        this.resolvedForCode = code;
        this.messageService.add({
          severity: 'warn',
          summary: '查無 PromoCode',
          detail: `找不到活動代碼「${code}」，無法儲存。`,
        });
      },
    });
  }

  private persist(promotionPkid: number): void {
    const value = this.form.getRawValue();
    const request: FeaturedPromoItemRequest = {
      pkid: this.item()?.pkid ?? 0,
      scheduleOn: this.scheduleOn(),
      trainingCenterPkid: this.trainingCenterPkid(),
      slot: this.slot(),
      promotionPkid,
      topic: value.topic.trim(),
      description: value.description.trim(),
    };

    this.saving.set(true);
    const save$ = this.item() ? this.service.update(request) : this.service.create(request);
    save$.subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.saved.emit(saved);
      },
      error: (error: HttpErrorResponse) => {
        this.saving.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '儲存失敗',
          detail: error.error?.detail ?? '無法儲存上稿資料。',
        });
      },
    });
  }

  protected cancel(): void {
    this.cancelled.emit();
  }
}
