import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { of, throwError } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { MessageService } from 'primeng/api';

import { FeaturedPromoItem } from '@core/models/featured-promo-item.model';
import { PromotionLookup } from '@core/models/promotion-lookup.model';
import { FeaturedPromoItemService } from '@core/services/featured-promo-item.service';
import { LookupService } from '@core/services/lookup.service';
import { FeaturedPromoItemForm } from './featured-promo-item-form';

describe('FeaturedPromoItemForm', () => {
  let fixture: ComponentFixture<FeaturedPromoItemForm>;
  let component: FeaturedPromoItemForm;
  let service: jasmine.SpyObj<FeaturedPromoItemService>;
  let lookupService: jasmine.SpyObj<LookupService>;

  const existing: FeaturedPromoItem = {
    pkid: 5,
    scheduleOn: '2026-03-16',
    trainingCenterPkid: 1,
    slot: 1,
    promotionPkid: 100,
    topic: '既有主題',
    description: '既有說明',
    promoCode: '20251204_SkillTrainAI',
  };

  const promotion: PromotionLookup = {
    pkid: 200,
    promoCode: '251211_GoogleAI',
    topic: 'Google AI 工具一次掌握',
    description: '不需技術基礎',
  };

  function build(inputs: Record<string, unknown>): void {
    fixture = TestBed.createComponent(FeaturedPromoItemForm);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('scheduleOn', '2026-03-16');
    fixture.componentRef.setInput('trainingCenterPkid', 1);
    fixture.componentRef.setInput('slot', 1);
    for (const [key, value] of Object.entries(inputs)) {
      fixture.componentRef.setInput(key, value);
    }
    fixture.detectChanges();
  }

  beforeEach(() => {
    service = jasmine.createSpyObj<FeaturedPromoItemService>('FeaturedPromoItemService', [
      'create',
      'update',
    ]);
    lookupService = jasmine.createSpyObj<LookupService>('LookupService', ['getPromotionByCode']);

    TestBed.configureTestingModule({
      imports: [FeaturedPromoItemForm],
      providers: [
        provideNoopAnimations(),
        { provide: FeaturedPromoItemService, useValue: service },
        { provide: LookupService, useValue: lookupService },
        MessageService,
      ],
    });
  });

  it('prefills the form and the resolved promotion from an existing item', () => {
    build({ item: existing });

    expect(component['form'].value).toEqual({
      promoCode: '20251204_SkillTrainAI',
      topic: '既有主題',
      description: '既有說明',
    });
    expect(component['resolvedPromotionPkid']()).toBe(100);
  });

  it('updates an existing item without re-looking-up the unchanged PromoCode', () => {
    build({ item: existing });
    service.update.and.returnValue(of(existing));
    let emitted: FeaturedPromoItem | undefined;
    component.saved.subscribe((i) => (emitted = i));

    component['save']();

    expect(lookupService.getPromotionByCode).not.toHaveBeenCalled();
    expect(service.update).toHaveBeenCalledWith(
      jasmine.objectContaining({ pkid: 5, slot: 1, promotionPkid: 100 }),
    );
    expect(emitted).toBe(existing);
  });

  it('resolves a typed PromoCode on blur and prefills empty Topic/Description', () => {
    build({});
    lookupService.getPromotionByCode.and.returnValue(of(promotion));

    component['form'].controls.promoCode.setValue('251211_GoogleAI');
    component['lookupPromoCode']();

    expect(lookupService.getPromotionByCode).toHaveBeenCalledWith('251211_GoogleAI');
    expect(component['resolvedPromotionPkid']()).toBe(200);
    expect(component['form'].value.topic).toBe('Google AI 工具一次掌握');
    expect(component['form'].value.description).toBe('不需技術基礎');
  });

  it('creates a new item, resolving the PromoCode to a Promotion_pkid before saving', () => {
    build({});
    lookupService.getPromotionByCode.and.returnValue(of(promotion));
    service.create.and.returnValue(of({ ...existing, pkid: 9, promotionPkid: 200 }));
    component['form'].setValue({
      promoCode: '251211_GoogleAI',
      topic: 'Google AI 工具一次掌握',
      description: '不需技術基礎',
    });
    let emitted: FeaturedPromoItem | undefined;
    component.saved.subscribe((i) => (emitted = i));

    component['save']();

    expect(lookupService.getPromotionByCode).toHaveBeenCalledWith('251211_GoogleAI');
    expect(service.create).toHaveBeenCalledWith(
      jasmine.objectContaining({ pkid: 0, promotionPkid: 200, slot: 1 }),
    );
    expect(emitted?.pkid).toBe(9);
  });

  it('warns and does not save when the PromoCode cannot be resolved', () => {
    build({});
    lookupService.getPromotionByCode.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 404 })),
    );
    const toast = spyOn(TestBed.inject(MessageService), 'add');
    component['form'].setValue({ promoCode: 'nope', topic: 'T', description: 'D' });

    component['save']();

    expect(service.create).not.toHaveBeenCalled();
    expect(component['resolvedPromotionPkid']()).toBeNull();
    expect(toast).toHaveBeenCalledWith(jasmine.objectContaining({ severity: 'warn' }));
  });

  it('does not save an invalid (empty) form', () => {
    build({});

    component['save']();

    expect(service.create).not.toHaveBeenCalled();
    expect(lookupService.getPromotionByCode).not.toHaveBeenCalled();
  });

  it('emits cancelled on cancel', () => {
    build({});
    let cancelled = false;
    component.cancelled.subscribe(() => (cancelled = true));

    component['cancel']();

    expect(cancelled).toBeTrue();
  });
});
