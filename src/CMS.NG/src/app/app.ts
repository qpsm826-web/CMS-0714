import { Component, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { Ripple } from 'primeng/ripple';

/** A leaf entry in the sidebar. `route` is undefined for features not built yet. */
export interface NavItem {
  label: string;
  icon: string;
  route?: string;
}

/** A collapsible sidebar group. */
export interface NavGroup {
  label: string;
  icon: string;
  items: NavItem[];
}

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, ToastModule, ConfirmDialogModule, Ripple],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  protected readonly title = signal('UWA');
  protected readonly collapsed = signal(false);

  protected readonly navGroups = signal<NavGroup[]>([
    { label: '首頁管理 Home', icon: 'pi pi-home', items: [] },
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

  /** Groups start collapsed except the ones holding implemented features. */
  protected readonly expandedGroups = signal<Set<string>>(
    new Set(['課程管理 Course', '系統管理 Admin']),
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
}
