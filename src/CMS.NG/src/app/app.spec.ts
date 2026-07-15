import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { ConfirmationService, MessageService } from 'primeng/api';

import { App } from './app';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter([]),
        provideNoopAnimations(),
        MessageService,
        ConfirmationService,
      ],
    }).compileComponents();
  });

  it('creates the app shell', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('renders the Admin nav group with the AppRole entry linking to /approles', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();

    const text: string = fixture.nativeElement.textContent;
    expect(text).toContain('系統管理 Admin');
    expect(text).toContain('角色 AppRole');

    const links: HTMLAnchorElement[] = Array.from(
      fixture.nativeElement.querySelectorAll('a.nav-item'),
    );
    const appRoleLink = links.find((link) => link.textContent?.includes('角色 AppRole'));
    expect(appRoleLink?.getAttribute('href')).toBe('/approles');
  });

  it('renders the Course nav group with the Partner entry linking to /partners', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();

    const text: string = fixture.nativeElement.textContent;
    expect(text).toContain('課程管理 Course');
    expect(text).toContain('合作廠商 Partner');

    const links: HTMLAnchorElement[] = Array.from(
      fixture.nativeElement.querySelectorAll('a.nav-item'),
    );
    const partnerLink = links.find((link) => link.textContent?.includes('合作廠商 Partner'));
    expect(partnerLink?.getAttribute('href')).toBe('/partners');
  });

  it('collapses and expands the sidebar', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();

    const shell = fixture.nativeElement.querySelector('.app-shell');
    expect(shell.classList).not.toContain('app-shell--collapsed');

    fixture.nativeElement.querySelector('.sidebar__toggle').click();
    fixture.detectChanges();

    expect(shell.classList).toContain('app-shell--collapsed');
  });
});
