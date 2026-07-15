import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { Confirmation, ConfirmationService, MessageService } from 'primeng/api';

import { CourseGroup } from '@core/models/course-group.model';
import { CourseGroupService } from '@core/services/course-group.service';
import { CourseGroupList } from './course-group-list';

describe('CourseGroupList', () => {
  let fixture: ComponentFixture<CourseGroupList>;
  let component: CourseGroupList;
  let service: jasmine.SpyObj<CourseGroupService>;
  let router: jasmine.SpyObj<Router>;
  let confirmationService: ConfirmationService;
  let messageService: MessageService;

  const courseGroups: CourseGroup[] = [
    { pkid: 1, description: '認證班' },
    { pkid: 2, description: '養成班' },
  ];

  beforeEach(async () => {
    sessionStorage.clear();

    service = jasmine.createSpyObj<CourseGroupService>('CourseGroupService', ['query', 'delete']);
    service.query.and.returnValue(of(courseGroups));
    service.delete.and.returnValue(of(void 0));

    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [CourseGroupList],
      providers: [
        provideNoopAnimations(),
        { provide: CourseGroupService, useValue: service },
        { provide: Router, useValue: router },
        ConfirmationService,
        MessageService,
      ],
    }).compileComponents();

    confirmationService = TestBed.inject(ConfirmationService);
    messageService = TestBed.inject(MessageService);

    fixture = TestBed.createComponent(CourseGroupList);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => sessionStorage.clear());

  it('loads course groups on init and renders one row per course group', () => {
    expect(service.query).toHaveBeenCalledTimes(1);

    const rows = fixture.nativeElement.querySelectorAll(
      'tbody tr[data-testid^="course-group-row-"]'
    );
    expect(rows.length).toBe(2);
    expect(fixture.nativeElement.textContent).toContain('認證班');
    expect(fixture.nativeElement.textContent).toContain('養成班');
  });

  it('applies the keyword filter, resets to page 1 and closes the drawer', () => {
    component['filters'].keyword = '認證';
    component['filterVisible'].set(true);
    component['page'].set({ first: 20, rows: 20 });

    component['applyFilters']();

    expect(service.query).toHaveBeenCalledWith(jasmine.objectContaining({ keyword: '認證' }));
    expect(component['page']().first).toBe(0);
    expect(component['filterVisible']()).toBeFalse();
  });

  it('persists filters, sort and page to session storage', () => {
    component['filters'].keyword = '認證';
    component['applyFilters']();
    component['onSort']({ field: 'description', order: -1 });
    component['onPage']({ first: 20, rows: 50 });

    expect(JSON.parse(sessionStorage.getItem('course-group-list-filters')!).keyword).toBe('認證');
    expect(JSON.parse(sessionStorage.getItem('course-group-list-sort')!)).toEqual({
      field: 'description',
      order: -1,
    });
    expect(JSON.parse(sessionStorage.getItem('course-group-list-page')!)).toEqual({
      first: 20,
      rows: 50,
    });
  });

  it('restores persisted filters when the component is recreated', () => {
    sessionStorage.setItem('course-group-list-filters', JSON.stringify({ keyword: '養成' }));

    const restored = TestBed.createComponent(CourseGroupList);
    restored.detectChanges();

    expect(service.query).toHaveBeenCalledWith(jasmine.objectContaining({ keyword: '養成' }));
  });

  it('clears the filters', () => {
    component['filters'].keyword = '認證';
    component['applyFilters']();

    component['clearFilters']();

    expect(component['filters']).toEqual({ keyword: null });
  });

  it('deletes a course group after confirmation and reloads the list', () => {
    spyOn(confirmationService, 'confirm').and.callFake((c: Confirmation) => {
      c.accept?.();
      return confirmationService;
    });
    service.query.calls.reset();

    component['confirmDelete'](courseGroups[0]);

    expect(service.delete).toHaveBeenCalledWith(1);
    expect(service.query).toHaveBeenCalledTimes(1);
  });

  it('surfaces the API message when a course group in use cannot be deleted', () => {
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
            error: { detail: '此課程群組仍有 5 筆資料使用中，無法刪除。' },
          })
      )
    );

    component['confirmDelete'](courseGroups[0]);

    expect(toast).toHaveBeenCalledWith(
      jasmine.objectContaining({
        severity: 'error',
        detail: '此課程群組仍有 5 筆資料使用中，無法刪除。',
      })
    );
  });

  it('navigates to add, view and edit', () => {
    component['add']();
    expect(router.navigate).toHaveBeenCalledWith(['/course-groups/new']);

    component['view'](courseGroups[0]);
    expect(router.navigate).toHaveBeenCalledWith(['/course-groups', 1]);

    component['edit'](courseGroups[0]);
    expect(router.navigate).toHaveBeenCalledWith(['/course-groups', 1, 'edit']);
  });
});
