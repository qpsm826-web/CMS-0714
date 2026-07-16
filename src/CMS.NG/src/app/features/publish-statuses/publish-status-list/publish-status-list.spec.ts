import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { Confirmation, ConfirmationService, MessageService } from 'primeng/api';

import { PublishStatus } from '@core/models/publish-status.model';
import { PublishStatusService } from '@core/services/publish-status.service';
import { PublishStatusList } from './publish-status-list';

describe('PublishStatusList', () => {
  let fixture: ComponentFixture<PublishStatusList>;
  let component: PublishStatusList;
  let service: jasmine.SpyObj<PublishStatusService>;
  let router: jasmine.SpyObj<Router>;
  let confirmationService: ConfirmationService;
  let messageService: MessageService;

  const statuses: PublishStatus[] = [
    { pkid: 1, description: '草稿', isDraft: true, isPublished: false, isDiscontinued: false },
    { pkid: 2, description: '已發布', isDraft: false, isPublished: true, isDiscontinued: false },
  ];

  beforeEach(async () => {
    sessionStorage.clear();

    service = jasmine.createSpyObj<PublishStatusService>('PublishStatusService', [
      'query',
      'delete',
    ]);
    service.query.and.returnValue(of(statuses));
    service.delete.and.returnValue(of(void 0));

    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [PublishStatusList],
      providers: [
        provideNoopAnimations(),
        { provide: PublishStatusService, useValue: service },
        { provide: Router, useValue: router },
        ConfirmationService,
        MessageService,
      ],
    }).compileComponents();

    confirmationService = TestBed.inject(ConfirmationService);
    messageService = TestBed.inject(MessageService);

    fixture = TestBed.createComponent(PublishStatusList);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => sessionStorage.clear());

  it('loads statuses on init and renders one row per status', () => {
    expect(service.query).toHaveBeenCalledTimes(1);

    const rows = fixture.nativeElement.querySelectorAll(
      'tbody tr[data-testid^="publish-status-row-"]'
    );
    expect(rows.length).toBe(2);
    expect(fixture.nativeElement.textContent).toContain('草稿');
    expect(fixture.nativeElement.textContent).toContain('已發布');
  });

  it('applies the keyword filter, resets to page 1 and closes the drawer', () => {
    component['filters'].keyword = '草稿';
    component['filterVisible'].set(true);
    component['page'].set({ first: 20, rows: 20 });

    component['applyFilters']();

    expect(service.query).toHaveBeenCalledWith(jasmine.objectContaining({ keyword: '草稿' }));
    expect(component['page']().first).toBe(0);
    expect(component['filterVisible']()).toBeFalse();
  });

  it('filters by the tri-state bool filters', () => {
    component['filters'].isPublished = true;

    component['applyFilters']();

    expect(service.query).toHaveBeenCalledWith(jasmine.objectContaining({ isPublished: true }));
  });

  it('persists filters, sort and page to session storage', () => {
    component['filters'].keyword = '草稿';
    component['applyFilters']();
    component['onSort']({ field: 'description', order: -1 });
    component['onPage']({ first: 20, rows: 50 });

    expect(JSON.parse(sessionStorage.getItem('publish-status-list-filters')!).keyword).toBe(
      '草稿'
    );
    expect(JSON.parse(sessionStorage.getItem('publish-status-list-sort')!)).toEqual({
      field: 'description',
      order: -1,
    });
    expect(JSON.parse(sessionStorage.getItem('publish-status-list-page')!)).toEqual({
      first: 20,
      rows: 50,
    });
  });

  it('restores persisted filters when the component is recreated', () => {
    sessionStorage.setItem(
      'publish-status-list-filters',
      JSON.stringify({ keyword: '停用' })
    );

    const restored = TestBed.createComponent(PublishStatusList);
    restored.detectChanges();

    expect(service.query).toHaveBeenCalledWith(jasmine.objectContaining({ keyword: '停用' }));
  });

  it('clears the filters', () => {
    component['filters'].keyword = '草稿';
    component['applyFilters']();

    component['clearFilters']();

    expect(component['filters']).toEqual({
      keyword: null,
      isDraft: null,
      isPublished: null,
      isDiscontinued: null,
    });
  });

  it('deletes a status after confirmation and reloads the list', () => {
    spyOn(confirmationService, 'confirm').and.callFake((c: Confirmation) => {
      c.accept?.();
      return confirmationService;
    });
    service.query.calls.reset();

    component['confirmDelete'](statuses[0]);

    expect(service.delete).toHaveBeenCalledWith(1);
    expect(service.query).toHaveBeenCalledTimes(1);
  });

  it('surfaces the API message when a status in use cannot be deleted', () => {
    spyOn(confirmationService, 'confirm').and.callFake((c: Confirmation) => {
      c.accept?.();
      return confirmationService;
    });
    const toast = spyOn(messageService, 'add');
    service.delete.and.returnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 409,
            error: { detail: '此發布狀態仍有 5 筆資料使用中，無法刪除。' },
          })
      )
    );

    component['confirmDelete'](statuses[0]);

    expect(toast).toHaveBeenCalledWith(
      jasmine.objectContaining({
        severity: 'error',
        detail: '此發布狀態仍有 5 筆資料使用中，無法刪除。',
      })
    );
  });

  it('navigates to add, view and edit', () => {
    component['add']();
    expect(router.navigate).toHaveBeenCalledWith(['/publish-statuses/new']);

    component['view'](statuses[0]);
    expect(router.navigate).toHaveBeenCalledWith(['/publish-statuses', 1]);

    component['edit'](statuses[0]);
    expect(router.navigate).toHaveBeenCalledWith(['/publish-statuses', 1, 'edit']);
  });
});
