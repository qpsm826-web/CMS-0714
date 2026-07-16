import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { of } from 'rxjs';

import { RowAuditEntry } from '@core/models/row-audit.model';
import { RowAuditService } from '@core/services/row-audit.service';
import { RowAuditBadge } from './row-audit-badge';

describe('RowAuditBadge', () => {
  let fixture: ComponentFixture<RowAuditBadge>;
  let service: jasmine.SpyObj<RowAuditService>;

  // Newest first, as the API returns it.
  const history: RowAuditEntry[] = [
    {
      dateTime: '2026-06-04T14:30:00',
      userName: 'alice',
      actionType: 'Update',
      actionDesc: 'Title, DisplayOrder',
    },
    {
      dateTime: '2026-06-03T09:00:00',
      userName: 'bob',
      actionType: 'Insert',
      actionDesc: 'C# Basics',
    },
  ];

  function createBadge(tableName: string, pkid: number | null): void {
    fixture = TestBed.createComponent(RowAuditBadge);
    fixture.componentRef.setInput('tableName', tableName);
    fixture.componentRef.setInput('pkid', pkid);
    fixture.detectChanges(); // runs the effect (fetch resolves synchronously)
    fixture.detectChanges(); // renders the signals the effect set
  }

  beforeEach(async () => {
    service = jasmine.createSpyObj<RowAuditService>('RowAuditService', ['getForRecord']);
    service.getForRecord.and.returnValue(of(history));

    await TestBed.configureTestingModule({
      imports: [RowAuditBadge],
      providers: [provideNoopAnimations(), { provide: RowAuditService, useValue: service }],
    }).compileComponents();
  });

  afterEach(() => fixture?.destroy());

  it('fetches this record’s history on load', () => {
    createBadge('Course', 123);
    expect(service.getForRecord).toHaveBeenCalledWith('Course', 123);
  });

  it('shows the most recent record inline on the badge', () => {
    createBadge('Course', 123);

    const latest = fixture.nativeElement.querySelector('[data-testid="row-audit-latest"]');
    expect(latest).toBeTruthy();
    const text = latest.textContent as string;
    expect(text).toContain('Update');
    expect(text).toContain('alice');
    expect(text).toContain('2026-06-04');
  });

  it('opens a dialog listing the full trail newest first when clicked', () => {
    createBadge('Course', 123);

    fixture.nativeElement.querySelector('[data-testid="row-audit-badge"]').click();
    fixture.detectChanges();

    const rows = document.querySelectorAll('[data-testid="row-audit-row"]');
    expect(rows.length).toBe(2);

    const table = document.querySelector('[data-testid="row-audit-table"]') as HTMLElement;
    expect(table.textContent).toContain('Title, DisplayOrder');
    expect(table.textContent).toContain('C# Basics');
  });

  it('shows a neutral empty state (badge and dialog) when there is no history', () => {
    service.getForRecord.and.returnValue(of([]));
    createBadge('Course', 123);

    expect(fixture.nativeElement.querySelector('[data-testid="row-audit-latest"]')).toBeNull();
    expect(fixture.nativeElement.querySelector('[data-testid="row-audit-empty"]')).toBeTruthy();

    fixture.nativeElement.querySelector('[data-testid="row-audit-badge"]').click();
    fixture.detectChanges();
    expect(document.querySelector('[data-testid="row-audit-dialog-empty"]')).toBeTruthy();
  });

  it('makes no request and shows the empty state in add mode (no pkid yet)', () => {
    createBadge('Course', null);

    expect(service.getForRecord).not.toHaveBeenCalled();
    expect(fixture.nativeElement.querySelector('[data-testid="row-audit-empty"]')).toBeTruthy();
  });
});
