import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { of } from 'rxjs';
import { Confirmation, ConfirmationService, MessageService } from 'primeng/api';

import { FeaturedPromoItem } from '@core/models/featured-promo-item.model';
import { FeaturedPromoItemService } from '@core/services/featured-promo-item.service';
import { LookupService } from '@core/services/lookup.service';
import { FeaturedPromoItemList } from './featured-promo-item-list';

describe('FeaturedPromoItemList', () => {
  let fixture: ComponentFixture<FeaturedPromoItemList>;
  let component: FeaturedPromoItemList;
  let service: jasmine.SpyObj<FeaturedPromoItemService>;
  let lookupService: jasmine.SpyObj<LookupService>;
  let confirmationService: ConfirmationService;

  const slot1: FeaturedPromoItem = {
    pkid: 1,
    scheduleOn: '2026-03-16',
    trainingCenterPkid: 1,
    slot: 1,
    promotionPkid: 100,
    topic: '主題一',
    description: '說明一',
    promoCode: '20251204_SkillTrainAI',
  };
  const slot2: FeaturedPromoItem = {
    pkid: 2,
    scheduleOn: '2026-03-16',
    trainingCenterPkid: 1,
    slot: 2,
    promotionPkid: 200,
    topic: '主題二',
    description: '說明二',
    promoCode: '251211_GoogleAI',
  };

  /** Create the board with a fixed Monday so the queried week is deterministic. */
  function build(): void {
    fixture = TestBed.createComponent(FeaturedPromoItemList);
    component = fixture.componentInstance;
    component['weekStart'].set(new Date(2026, 2, 16)); // 2026-03-16
    fixture.detectChanges();
  }

  beforeEach(() => {
    sessionStorage.clear();

    service = jasmine.createSpyObj<FeaturedPromoItemService>('FeaturedPromoItemService', [
      'query',
      'delete',
      'move',
    ]);
    service.query.and.returnValue(of([slot1, slot2]));
    service.delete.and.returnValue(of(void 0));
    service.move.and.returnValue(of(void 0));

    lookupService = jasmine.createSpyObj<LookupService>('LookupService', ['getTrainingCenters']);
    lookupService.getTrainingCenters.and.returnValue(
      of([
        { pkid: 1, name: '台北' },
        { pkid: 2, name: '新竹' },
      ]),
    );

    TestBed.configureTestingModule({
      imports: [FeaturedPromoItemList],
      providers: [
        provideNoopAnimations(),
        { provide: FeaturedPromoItemService, useValue: service },
        { provide: LookupService, useValue: lookupService },
        ConfirmationService,
        MessageService,
      ],
    });

    confirmationService = TestBed.inject(ConfirmationService);
  });

  afterEach(() => sessionStorage.clear());

  it('loads the training centers, defaults to the first tab and queries that week', () => {
    build();

    expect(component['activeTcPkid']()).toBe(1);
    expect(service.query).toHaveBeenCalledWith({
      trainingCenterPkid: 1,
      scheduleOnFrom: '2026-03-16',
      scheduleOnTo: '2026-03-22',
    });
  });

  it('renders the training-center tabs and a cell per day × slot', () => {
    build();

    expect(fixture.nativeElement.querySelector('[data-testid="tc-tab-1"]')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('[data-testid="tc-tab-2"]')).toBeTruthy();
    // Monday 3/16 slot 1 shows the joined PromoCode, slot 3 is an empty cell.
    expect(component['itemAt']('2026-03-16', 1)?.promoCode).toBe('20251204_SkillTrainAI');
    expect(component['itemAt']('2026-03-16', 3)).toBeUndefined();
    expect(fixture.nativeElement.textContent).toContain('20251204_SkillTrainAI');
  });

  it('switches training center, reloads and persists the tab', () => {
    build();
    service.query.calls.reset();

    component['selectTrainingCenter'](2);

    expect(component['activeTcPkid']()).toBe(2);
    expect(service.query).toHaveBeenCalledWith(
      jasmine.objectContaining({ trainingCenterPkid: 2 }),
    );
    expect(sessionStorage.getItem('featured-promo-item-tc')).toBe('2');
  });

  it('navigates weeks by seven days, updating the label and the queried range', () => {
    build();
    service.query.calls.reset();

    component['nextWeek']();

    expect(component['weekRangeLabel']()).toBe('3/23 -- 3/29');
    expect(service.query).toHaveBeenCalledWith(
      jasmine.objectContaining({ scheduleOnFrom: '2026-03-23', scheduleOnTo: '2026-03-29' }),
    );

    component['prevWeek']();
    expect(component['weekRangeLabel']()).toBe('3/16 -- 3/22');
  });

  it('opens the inline editor for an existing row, a new cell and a paste', () => {
    build();

    component['startEdit'](slot1);
    expect(component['editing']()).toEqual(
      jasmine.objectContaining({ scheduleOn: '2026-03-16', slot: 1, item: slot1, seed: null }),
    );

    component['startNew']('2026-03-17', 3);
    expect(component['editing']()).toEqual(
      jasmine.objectContaining({ scheduleOn: '2026-03-17', slot: 3, item: null, seed: null }),
    );

    // Paste is a no-op until something is copied.
    component['editing'].set(null);
    component['startPaste']('2026-03-18', 1);
    expect(component['editing']()).toBeNull();

    component['copy'](slot2);
    component['startPaste']('2026-03-18', 1);
    expect(component['editing']()!.seed).toEqual(
      jasmine.objectContaining({ promotionPkid: 200, promoCode: '251211_GoogleAI' }),
    );
  });

  it('moves a row down a slot via the service and reloads', () => {
    build();
    service.query.calls.reset();

    component['moveDown'](slot1);

    expect(service.move).toHaveBeenCalledWith(1, 1);
    expect(service.query).toHaveBeenCalledTimes(1);
  });

  it('deletes a row after confirmation and reloads', () => {
    build();
    spyOn(confirmationService, 'confirm').and.callFake((c: Confirmation) => {
      c.accept?.();
      return confirmationService;
    });
    service.query.calls.reset();

    component['confirmDelete'](slot1);

    expect(service.delete).toHaveBeenCalledWith(1);
    expect(service.query).toHaveBeenCalledTimes(1);
  });

  it('closes the editor and reloads after a save', () => {
    build();
    component['editing'].set({ scheduleOn: '2026-03-16', slot: 1, item: slot1, seed: null });
    service.query.calls.reset();

    component['onSaved']();

    expect(component['editing']()).toBeNull();
    expect(service.query).toHaveBeenCalledTimes(1);
  });
});
