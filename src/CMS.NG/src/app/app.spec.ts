import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { ConfirmationService, MessageService } from 'primeng/api';

import { AuthService } from '@core/services/auth.service';
import { App } from './app';

interface FakeAuthOptions {
  authenticated?: boolean;
  admin?: boolean;
  userName?: string;
}

/** Minimal AuthService stand-in exposing the signal-shaped getters the shell reads. */
function fakeAuth(opts: FakeAuthOptions = {}) {
  return {
    isAuthenticated: () => opts.authenticated ?? true,
    isAdmin: () => opts.admin ?? true,
    userName: () => opts.userName ?? 'Helen Chen',
    logout: jasmine.createSpy('logout'),
  };
}

async function createApp(opts: FakeAuthOptions = {}) {
  await TestBed.configureTestingModule({
    imports: [App],
    providers: [
      provideRouter([]),
      provideNoopAnimations(),
      MessageService,
      ConfirmationService,
      { provide: AuthService, useValue: fakeAuth(opts) },
    ],
  }).compileComponents();

  const fixture = TestBed.createComponent(App);
  fixture.detectChanges();
  return fixture;
}

describe('App', () => {
  it('creates the app shell', async () => {
    const fixture = await createApp();
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('shows the signed-in user name in the top bar', async () => {
    const fixture = await createApp({ userName: 'Helen Chen' });
    expect(fixture.nativeElement.querySelector('.topbar__username').textContent).toContain(
      'Helen Chen',
    );
  });

  it('links the top-bar user to the My Profile page', async () => {
    const fixture = await createApp();

    const profileLink: HTMLAnchorElement = fixture.nativeElement.querySelector(
      '[data-testid="profile-link"]',
    );
    expect(profileLink).not.toBeNull();
    expect(profileLink.getAttribute('href')).toBe('/profile');
  });

  it('renders the Admin nav group for admins, with AppRole linking to /approles', async () => {
    const fixture = await createApp({ admin: true });

    const text: string = fixture.nativeElement.textContent;
    expect(text).toContain('系統管理 Admin');
    expect(text).toContain('角色 AppRole');

    const links: HTMLAnchorElement[] = Array.from(
      fixture.nativeElement.querySelectorAll('a.nav-item'),
    );
    const appRoleLink = links.find((link) => link.textContent?.includes('角色 AppRole'));
    expect(appRoleLink?.getAttribute('href')).toBe('/approles');
  });

  it('hides the Admin nav group from non-admin users', async () => {
    const fixture = await createApp({ admin: false });

    const text: string = fixture.nativeElement.textContent;
    expect(text).not.toContain('系統管理 Admin');
    expect(text).not.toContain('角色 AppRole');
  });

  it('renders the Course nav group with the Partner entry linking to /partners', async () => {
    const fixture = await createApp();

    const text: string = fixture.nativeElement.textContent;
    expect(text).toContain('課程管理 Course');
    expect(text).toContain('合作廠商 Partner');

    const links: HTMLAnchorElement[] = Array.from(
      fixture.nativeElement.querySelectorAll('a.nav-item'),
    );
    const partnerLink = links.find((link) => link.textContent?.includes('合作廠商 Partner'));
    expect(partnerLink?.getAttribute('href')).toBe('/partners');
  });

  it('collapses and expands the sidebar', async () => {
    const fixture = await createApp();

    const shell = fixture.nativeElement.querySelector('.app-shell');
    expect(shell.classList).not.toContain('app-shell--collapsed');

    fixture.nativeElement.querySelector('.sidebar__toggle').click();
    fixture.detectChanges();

    expect(shell.classList).toContain('app-shell--collapsed');
  });

  it('does not render the sidebar when unauthenticated', async () => {
    const fixture = await createApp({ authenticated: false });

    expect(fixture.nativeElement.querySelector('.app-shell')).toBeNull();
    expect(fixture.nativeElement.querySelector('.auth-shell')).not.toBeNull();
  });
});
