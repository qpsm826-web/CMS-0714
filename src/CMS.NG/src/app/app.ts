import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ButtonModule } from 'primeng/button';
import { Ripple } from 'primeng/ripple';

import { AuthService } from '@core/services/auth.service';

/** A leaf entry in the sidebar. `route` is undefined for features not built yet. */
export interface NavItem {
  label: string;
  icon: string;
  route?: string;
}

/** A collapsible sidebar group. `adminOnly` groups are hidden from non-admin users. */
export interface NavGroup {
  label: string;
  icon: string;
  items: NavItem[];
  adminOnly?: boolean;
}

@Component({
  selector: 'app-root',
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    ToastModule,
    ConfirmDialogModule,
    ButtonModule,
    Ripple,
  ],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  private readonly auth = inject(AuthService);

  protected readonly title = signal('UWA');
  protected readonly collapsed = signal(false);

  protected readonly isAuthenticated = this.auth.isAuthenticated;
  protected readonly userName = this.auth.userName;
  protected readonly isAdmin = this.auth.isAdmin;

  private readonly allNavGroups = signal<NavGroup[]>([
    {
      label: '首頁管理 Home',
      icon: 'pi pi-home',
      items: [
        {
          label: '上稿作業 FeaturedPromoItem',
          icon: 'pi pi-calendar',
          route: '/featured-promo-items',
        },
      ],
    },
    {
      label: '課程管理 Course',
      icon: 'pi pi-folder',
      items: [
        { label: '課程 Course', icon: 'pi pi-book', route: '/courses' },
        { label: '合作廠商 Partner', icon: 'pi pi-building', route: '/partners' },
        { label: '課程群組 CourseGroup', icon: 'pi pi-sitemap', route: '/course-groups' },
      ],
    },
    { label: '說明會 Seminar', icon: 'pi pi-comments', items: [] },
    { label: '活動管理 Promotion', icon: 'pi pi-megaphone', items: [] },
    { label: '線上報名 Forms', icon: 'pi pi-file-edit', items: [] },
    { label: '網站資訊 WebInfo', icon: 'pi pi-globe', items: [] },
    { label: '考試中心 TestingCenter', icon: 'pi pi-check-circle', items: [] },
    {
      label: '系統管理 Admin',
      icon: 'pi pi-shield',
      adminOnly: true,
      items: [
        { label: '角色 AppRole', icon: 'pi pi-id-card', route: '/approles' },
        { label: '使用者 AppUser', icon: 'pi pi-user', route: '/appusers' },
        {
          label: '發布狀態 PublishStatus',
          icon: 'pi pi-flag',
          route: '/publish-statuses',
        },
      ],
    },
  ]);

  /** Admin-only groups are dropped for users whose token roles do not include "Admin". */
  protected readonly navGroups = computed(() =>
    this.allNavGroups().filter((group) => !group.adminOnly || this.isAdmin()),
  );

  /** Groups start collapsed except the ones holding implemented features. */
  protected readonly expandedGroups = signal<Set<string>>(
    new Set(['首頁管理 Home', '課程管理 Course', '系統管理 Admin']),
  );

  protected toggleSidebar(): void {
    this.collapsed.update((value) => !value);
  }

  protected toggleGroup(group: NavGroup): void {
    this.expandedGroups.update((expanded) => {
      const next = new Set(expanded);
      if (next.has(group.label)) {
        next.delete(group.label);
      } else {
        next.add(group.label);
      }
      return next;
    });
  }

  protected isExpanded(group: NavGroup): boolean {
    return this.expandedGroups().has(group.label);
  }

  protected logout(): void {
    this.auth.logout();
  }
}
