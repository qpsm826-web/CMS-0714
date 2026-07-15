import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TableModule, TableLazyLoadEvent } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DrawerModule } from 'primeng/drawer';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { CheckboxModule } from 'primeng/checkbox';
import { TooltipModule } from 'primeng/tooltip';
import { AutoFocus } from 'primeng/autofocus';
import { ConfirmationService, MessageService } from 'primeng/api';
import { HttpErrorResponse } from '@angular/common/http';
import { forkJoin, map, switchMap } from 'rxjs';

import { Course, CourseQuery, CourseRequest } from '@core/models/course.model';
import { CourseService } from '@core/services/course.service';
import { LookupService } from '@core/services/lookup.service';
import { PartnerLookup } from '@core/models/partner-lookup.model';
import { CourseGroupLookup } from '@core/models/course-group-lookup.model';
import { PublishStatusLookup } from '@core/models/publish-status-lookup.model';
import { toIso, fromIso } from '@core/utils/date.util';

const FILTERS_KEY = 'course-list-filters';
const SORT_KEY = 'course-list-sort';
const PAGE_KEY = 'course-list-page';

interface SortState {
  field: string;
  order: number;
}

interface PageState {
  first: number;
  rows: number;
}

interface TriStateOption {
  label: string;
  value: boolean | null;
}

/** Columns the list table edits in place — everything except pkid and the two FK lookups. */
type EditableField =
  | 'displayOrder'
  | 'courseId'
  | 'prodCourseId'
  | 'title'
  | 'publishStatusPkid'
  | 'scheduleOn'
  | 'scheduleOff'
  | 'hour'
  | 'listPrice'
  | 'learningCredit'
  | 'canRepeat';

interface EditingCell {
  pkid: number;
  field: EditableField;
}

function emptyFilters(): CourseQuery {
  return {
    keyword: null,
    partnerPkid: null,
    courseGroupPkid: null,
    publishStatusPkid: null,
    scheduleOnFrom: null,
    scheduleOnTo: null,
    scheduleOffFrom: null,
    scheduleOffTo: null,
    canRepeat: null,
  };
}

@Component({
  selector: 'app-course-list',
  imports: [
    FormsModule,
    TableModule,
    ButtonModule,
    DrawerModule,
    InputTextModule,
    InputNumberModule,
    SelectModule,
    DatePickerModule,
    CheckboxModule,
    TooltipModule,
    AutoFocus,
    DatePipe,
  ],
  templateUrl: './course-list.html',
  styleUrl: './course-list.scss',
})
export class CourseList implements OnInit {
  private readonly service = inject(CourseService);
  private readonly lookupService = inject(LookupService);
  private readonly router = inject(Router);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly messageService = inject(MessageService);

  protected readonly triStateOptions: TriStateOption[] = [
    { label: '全部', value: null },
    { label: '是', value: true },
    { label: '否', value: false },
  ];

  protected readonly courses = signal<Course[]>([]);
  protected readonly loading = signal(false);
  protected readonly filterVisible = signal(false);

  protected readonly partners = signal<PartnerLookup[]>([]);
  protected readonly courseGroups = signal<CourseGroupLookup[]>([]);
  protected readonly publishStatuses = signal<PublishStatusLookup[]>([]);

  /** Filters bound to the drawer; only applied to the table on 查詢. */
  protected filters: CourseQuery = this.readFilters();

  /** p-datepicker needs Date objects; filters carries the ISO strings sent to the API. */
  protected scheduleOnFromDate: Date | null = this.filters.scheduleOnFrom
    ? fromIso(this.filters.scheduleOnFrom)
    : null;
  protected scheduleOnToDate: Date | null = this.filters.scheduleOnTo
    ? fromIso(this.filters.scheduleOnTo)
    : null;
  protected scheduleOffFromDate: Date | null = this.filters.scheduleOffFrom
    ? fromIso(this.filters.scheduleOffFrom)
    : null;
  protected scheduleOffToDate: Date | null = this.filters.scheduleOffTo
    ? fromIso(this.filters.scheduleOffTo)
    : null;

  protected readonly sort = signal<SortState>(this.readSort());
  protected readonly page = signal<PageState>(this.readPage());

  /** The single cell currently in inline-edit mode, or null when none is. */
  protected readonly editing = signal<EditingCell | null>(null);
  /** Inline validation message shown under the active editor; blocks the save. */
  protected readonly editError = signal<string | null>(null);
  /** True while a save round-trip is in flight, to ignore further blur/change events. */
  protected readonly savingEdit = signal(false);
  /** Working value bound to the active editor; committed to the row only on success. */
  protected editValue: string | number | boolean | Date | null = null;

  ngOnInit(): void {
    forkJoin({
      partners: this.lookupService.getPartners(),
      courseGroups: this.lookupService.getCourseGroups(),
      publishStatuses: this.lookupService.getPublishStatuses(),
    }).subscribe(({ partners, courseGroups, publishStatuses }) => {
      this.partners.set(partners);
      this.courseGroups.set(courseGroups);
      this.publishStatuses.set(publishStatuses);
    });

    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.service.query(this.filters).subscribe({
      next: (courses) => {
        this.courses.set(courses);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.messageService.add({
          severity: 'error',
          summary: '載入失敗',
          detail: '無法取得課程清單。',
        });
      },
    });
  }

  protected get hasActiveFilters(): boolean {
    const f = this.filters;
    return !!(
      f.keyword ||
      f.partnerPkid != null ||
      f.courseGroupPkid != null ||
      f.publishStatusPkid != null ||
      f.scheduleOnFrom ||
      f.scheduleOnTo ||
      f.scheduleOffFrom ||
      f.scheduleOffTo ||
      f.canRepeat != null
    );
  }

  protected applyFilters(): void {
    this.filters.scheduleOnFrom = this.scheduleOnFromDate ? toIso(this.scheduleOnFromDate) : null;
    this.filters.scheduleOnTo = this.scheduleOnToDate ? toIso(this.scheduleOnToDate) : null;
    this.filters.scheduleOffFrom = this.scheduleOffFromDate
      ? toIso(this.scheduleOffFromDate)
      : null;
    this.filters.scheduleOffTo = this.scheduleOffToDate ? toIso(this.scheduleOffToDate) : null;

    this.writeFilters();
    this.page.update((p) => ({ ...p, first: 0 }));
    this.writePage();
    this.filterVisible.set(false);
    this.load();
  }

  protected clearFilters(): void {
    this.filters = emptyFilters();
    this.scheduleOnFromDate = null;
    this.scheduleOnToDate = null;
    this.scheduleOffFromDate = null;
    this.scheduleOffToDate = null;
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

  protected view(course: Course): void {
    this.router.navigate(['/courses', course.pkid]);
  }

  protected edit(course: Course): void {
    this.router.navigate(['/courses', course.pkid, 'edit']);
  }

  protected add(): void {
    this.router.navigate(['/courses/new']);
  }

  protected confirmDelete(course: Course): void {
    this.confirmationService.confirm({
      header: '刪除課程',
      message: `確定要刪除主代碼 <b>${course.pkid}</b>「${course.courseId} ${course.title}」？`,
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: '刪除',
      rejectLabel: '取消',
      acceptButtonStyleClass: 'p-button-danger',
      accept: () => this.delete(course),
    });
  }

  private delete(course: Course): void {
    this.service.delete(course.pkid).subscribe({
      next: () => {
        this.messageService.add({
          severity: 'success',
          summary: '刪除成功',
          detail: `課程「${course.title}」已刪除。`,
        });
        this.load();
      },
      error: (error: HttpErrorResponse) => {
        this.messageService.add({
          severity: 'error',
          summary: '刪除失敗',
          detail: error.error?.detail ?? '無法刪除此課程。',
        });
      },
    });
  }

  // ---------- inline editing ----------

  protected isEditing(course: Course, field: EditableField): boolean {
    const cell = this.editing();
    return cell?.pkid === course.pkid && cell.field === field;
  }

  /** Double-click handler: opens the editor for one cell, seeding it from the row. */
  protected startEdit(course: Course, field: EditableField): void {
    if (this.savingEdit()) {
      return;
    }
    this.editError.set(null);
    this.editValue = this.seedEditor(course, field);
    this.editing.set({ pkid: course.pkid, field });
  }

  protected cancelEdit(): void {
    this.editing.set(null);
    this.editError.set(null);
  }

  /**
   * Blur handler: validates the working value and, if valid, persists it. Invalid values keep the
   * cell in edit mode with an inline error; a rejected save reverts the cell and toasts the error.
   * Idempotent — once a save starts the cell leaves edit mode, so a trailing blur/change is a no-op.
   */
  protected commit(course: Course, field: EditableField): void {
    if (!this.isEditing(course, field) || this.savingEdit()) {
      return;
    }

    const value = this.normalize(field, this.editValue);
    const error = this.validate(course, field, value);
    if (error) {
      this.editError.set(error);
      return;
    }

    this.persist(course, field, value);
  }

  private seedEditor(
    course: Course,
    field: EditableField,
  ): string | number | boolean | Date | null {
    switch (field) {
      case 'scheduleOn':
        return fromIso(course.scheduleOn);
      case 'scheduleOff':
        return fromIso(course.scheduleOff);
      case 'publishStatusPkid':
        return course.publishStatusPkid;
      default:
        return course[field];
    }
  }

  private normalize(
    field: EditableField,
    value: string | number | boolean | Date | null,
  ): string | number | boolean | Date | null {
    if (
      (field === 'title' || field === 'courseId' || field === 'prodCourseId') &&
      typeof value === 'string'
    ) {
      return value.trim();
    }
    return value;
  }

  /** Returns a Traditional-Chinese error message when the value is invalid, else null. */
  private validate(
    course: Course,
    field: EditableField,
    value: string | number | boolean | Date | null,
  ): string | null {
    switch (field) {
      case 'title':
      case 'courseId':
      case 'prodCourseId':
        return typeof value === 'string' && value.length > 0 ? null : '此欄位為必填。';
      case 'displayOrder':
        return this.validateNumber(value, false);
      case 'hour':
      case 'listPrice':
      case 'learningCredit':
        return this.validateNumber(value, true);
      case 'publishStatusPkid':
        return value == null ? '請選擇上架狀態。' : null;
      case 'canRepeat':
        return null;
      case 'scheduleOn': {
        const invalid = this.validateDate(value);
        if (invalid) {
          return invalid;
        }
        return (value as Date) > fromIso(course.scheduleOff) ? '上架日期不可晚於下架日期。' : null;
      }
      case 'scheduleOff': {
        const invalid = this.validateDate(value);
        if (invalid) {
          return invalid;
        }
        return fromIso(course.scheduleOn) > (value as Date) ? '上架日期不可晚於下架日期。' : null;
      }
    }
  }

  private validateNumber(
    value: string | number | boolean | Date | null,
    nonNegative: boolean,
  ): string | null {
    if (typeof value !== 'number' || Number.isNaN(value)) {
      return '請輸入有效數字。';
    }
    if (nonNegative && value < 0) {
      return '數值不可為負數。';
    }
    return null;
  }

  private validateDate(value: string | number | boolean | Date | null): string | null {
    return value instanceof Date && !Number.isNaN(value.getTime()) ? null : '請輸入有效日期。';
  }

  /**
   * Re-reads the full course (the list row omits the n-n pkid lists) so the update does not wipe
   * the course's certifications / job categories, applies the one edited field, then saves.
   */
  private persist(
    course: Course,
    field: EditableField,
    value: string | number | boolean | Date | null,
  ): void {
    this.savingEdit.set(true);
    this.service
      .getById(course.pkid)
      .pipe(
        map((full) => this.applyField(this.toRequest(full), field, value)),
        switchMap((request) => this.service.update(request)),
      )
      .subscribe({
        next: (updated) => {
          this.savingEdit.set(false);
          this.courses.update((list) => list.map((c) => (c.pkid === updated.pkid ? updated : c)));
          this.editing.set(null);
          this.editError.set(null);
        },
        error: (error: HttpErrorResponse) => {
          this.savingEdit.set(false);
          this.editing.set(null);
          this.editError.set(null);
          this.messageService.add({
            severity: 'error',
            summary: '儲存失敗',
            detail: error.error?.detail ?? '無法更新此欄位。',
          });
        },
      });
  }

  private applyField(
    request: CourseRequest,
    field: EditableField,
    value: string | number | boolean | Date | null,
  ): CourseRequest {
    switch (field) {
      case 'scheduleOn':
        request.scheduleOn = toIso(value as Date);
        break;
      case 'scheduleOff':
        request.scheduleOff = toIso(value as Date);
        break;
      case 'displayOrder':
      case 'hour':
      case 'listPrice':
      case 'learningCredit':
      case 'publishStatusPkid':
        request[field] = value as number;
        break;
      case 'canRepeat':
        request.canRepeat = value as boolean;
        break;
      default:
        request[field] = value as string;
    }
    return request;
  }

  private toRequest(course: Course): CourseRequest {
    return {
      pkid: course.pkid,
      title: course.title,
      officialTitle: course.officialTitle,
      courseId: course.courseId,
      prodCourseId: course.prodCourseId,
      friendlyUrl: course.friendlyUrl,
      displayOrder: course.displayOrder,
      partnerPkid: course.partnerPkid,
      courseGroupPkid: course.courseGroupPkid,
      publishStatusPkid: course.publishStatusPkid,
      scheduleOn: course.scheduleOn,
      scheduleOff: course.scheduleOff,
      hour: course.hour,
      listPrice: course.listPrice,
      learningCredit: course.learningCredit,
      material: course.material,
      objective: course.objective,
      target: course.target,
      prerequisites: course.prerequisites,
      outline: course.outline,
      towardCertOrExam: course.towardCertOrExam,
      note: course.note,
      otherInfo: course.otherInfo,
      canRepeat: course.canRepeat,
      certificationPkids: course.certifications.map((c) => c.pkid),
      jobCategoryPkids: course.jobCategories.map((j) => j.pkid),
    };
  }

  // ---------- session storage ----------

  private readFilters(): CourseQuery {
    const raw = sessionStorage.getItem(FILTERS_KEY);
    if (!raw) {
      return emptyFilters();
    }
    try {
      return { ...emptyFilters(), ...(JSON.parse(raw) as CourseQuery) };
    } catch {
      return emptyFilters();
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
