import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { environment } from '@env';
import {
  FeaturedPromoItem,
  FeaturedPromoItemRequest,
} from '@core/models/featured-promo-item.model';
import { FeaturedPromoItemService } from './featured-promo-item.service';

describe('FeaturedPromoItemService', () => {
  const baseUrl = `${environment.apiBaseUrl}/featuredpromoitems`;

  let service: FeaturedPromoItemService;
  let httpMock: HttpTestingController;

  const slot1: FeaturedPromoItem = {
    pkid: 1,
    scheduleOn: '2026-03-16',
    trainingCenterPkid: 1,
    slot: 1,
    promotionPkid: 100,
    topic: '成為能 AI 協作的程式設計師',
    description: '轉職就業養成班',
    promoCode: '20251204_SkillTrainAI',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [FeaturedPromoItemService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(FeaturedPromoItemService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('GETs all items', () => {
    let result: FeaturedPromoItem[] | undefined;
    service.getAll().subscribe((items) => (result = items));

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('GET');
    req.flush([slot1]);

    expect(result).toEqual([slot1]);
  });

  it('POSTs the training-center + one-week filter to /query', () => {
    const query = {
      trainingCenterPkid: 1,
      scheduleOnFrom: '2026-03-16',
      scheduleOnTo: '2026-03-22',
    };
    service.query(query).subscribe();

    const req = httpMock.expectOne(`${baseUrl}/query`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(query);
    req.flush([slot1]);
  });

  it('POSTs a new item with pkid = 0 since it is server-generated', () => {
    const request: FeaturedPromoItemRequest = {
      pkid: 0,
      scheduleOn: '2026-03-16',
      trainingCenterPkid: 1,
      slot: 2,
      promotionPkid: 100,
      topic: 'T',
      description: 'D',
    };
    service.create(request).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush({ ...slot1, ...request });
  });

  it('PUTs an update with the pkid in the body and no route param', () => {
    const request: FeaturedPromoItemRequest = {
      pkid: 1,
      scheduleOn: '2026-03-16',
      trainingCenterPkid: 1,
      slot: 1,
      promotionPkid: 100,
      topic: 'T2',
      description: 'D2',
    };
    service.update(request).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.pkid).toBe(1);
    req.flush({ ...slot1, ...request });
  });

  it('DELETEs by pkid', () => {
    service.delete(1).subscribe();

    const req = httpMock.expectOne(`${baseUrl}/1`);
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
  });

  it('POSTs a slot move with the direction in the body', () => {
    service.move(1, 1).subscribe();

    const req = httpMock.expectOne(`${baseUrl}/1/move`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ direction: 1 });
    req.flush(null);
  });
});
