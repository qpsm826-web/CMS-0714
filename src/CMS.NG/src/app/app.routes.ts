import { Routes } from '@angular/router';
import { authGuard } from '@core/guards/auth.guard';
import { adminGuard } from '@core/guards/admin.guard';

/** Public login route, then every app route behind the auth guard. */
export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('@features/auth/login/login').then((m) => m.Login),
    title: '登入 Login',
  },
  {
    path: '',
    canActivateChild: [authGuard],
    children: appRoutes(),
  },
];

/** The authenticated application routes. */
function appRoutes(): Routes {
  return [
    { path: '', pathMatch: 'full', redirectTo: 'approles' },
    {
      path: 'profile',
      loadComponent: () => import('@features/profile/profile').then((m) => m.Profile),
      title: '個人資料 My Profile',
    },
    // 系統管理 Admin areas — Admin role required. adminGuard bounces a non-Admin (reaching these by
    // direct URL) to /courses; the API also enforces [Authorize(Roles="Admin")] as the real boundary.
    {
      path: 'approles',
      canActivate: [adminGuard],
      loadComponent: () =>
        import('@features/approles/approle-list/approle-list').then((m) => m.AppRoleList),
      title: '角色 AppRole',
    },
    {
      path: 'approles/new',
      canActivate: [adminGuard],
      loadComponent: () =>
        import('@features/approles/approle-form/approle-form').then((m) => m.AppRoleForm),
      title: '新增角色',
    },
    {
      // Must stay below 'approles/new' — roleId is a free-form string PK.
      path: 'approles/:id',
      canActivate: [adminGuard],
      loadComponent: () =>
        import('@features/approles/approle-detail/approle-detail').then((m) => m.AppRoleDetail),
      title: '檢視角色',
    },
    {
      path: 'approles/:id/edit',
      canActivate: [adminGuard],
      loadComponent: () =>
        import('@features/approles/approle-form/approle-form').then((m) => m.AppRoleForm),
      title: '編輯角色',
    },
    {
      path: 'appusers',
      canActivate: [adminGuard],
      loadComponent: () =>
        import('@features/appusers/appuser-list/appuser-list').then((m) => m.AppUserList),
      title: '使用者 AppUser',
    },
    {
      path: 'appusers/new',
      canActivate: [adminGuard],
      loadComponent: () =>
        import('@features/appusers/appuser-form/appuser-form').then((m) => m.AppUserForm),
      title: '新增使用者',
    },
    {
      // Must stay below 'appusers/new' — userId is a free-form string PK.
      path: 'appusers/:id',
      canActivate: [adminGuard],
      loadComponent: () =>
        import('@features/appusers/appuser-detail/appuser-detail').then((m) => m.AppUserDetail),
      title: '檢視使用者',
    },
    {
      path: 'appusers/:id/edit',
      canActivate: [adminGuard],
      loadComponent: () =>
        import('@features/appusers/appuser-form/appuser-form').then((m) => m.AppUserForm),
      title: '編輯使用者',
    },
    {
      path: 'publish-statuses',
      canActivate: [adminGuard],
      loadComponent: () =>
        import('@features/publish-statuses/publish-status-list/publish-status-list').then(
          (m) => m.PublishStatusList,
        ),
      title: '發布狀態 PublishStatus',
    },
    {
      path: 'publish-statuses/new',
      canActivate: [adminGuard],
      loadComponent: () =>
        import('@features/publish-statuses/publish-status-form/publish-status-form').then(
          (m) => m.PublishStatusForm,
        ),
      title: '新增發布狀態',
    },
    {
      // Must stay below 'publish-statuses/new' or /publish-statuses/new binds id = 'new'.
      path: 'publish-statuses/:id',
      canActivate: [adminGuard],
      loadComponent: () =>
        import('@features/publish-statuses/publish-status-detail/publish-status-detail').then(
          (m) => m.PublishStatusDetail,
        ),
      title: '檢視發布狀態',
    },
    {
      path: 'publish-statuses/:id/edit',
      canActivate: [adminGuard],
      loadComponent: () =>
        import('@features/publish-statuses/publish-status-form/publish-status-form').then(
          (m) => m.PublishStatusForm,
        ),
      title: '編輯發布狀態',
    },
    {
      path: 'partners',
      loadComponent: () =>
        import('@features/partners/partner-list/partner-list').then((m) => m.PartnerList),
      title: '合作廠商 Partner',
    },
    {
      path: 'partners/new',
      loadComponent: () =>
        import('@features/partners/partner-form/partner-form').then((m) => m.PartnerForm),
      title: '新增合作廠商',
    },
    {
      // Must stay below 'partners/new' or /partners/new binds id = 'new'.
      path: 'partners/:id',
      loadComponent: () =>
        import('@features/partners/partner-detail/partner-detail').then((m) => m.PartnerDetail),
      title: '檢視合作廠商',
    },
    {
      path: 'partners/:id/edit',
      loadComponent: () =>
        import('@features/partners/partner-form/partner-form').then((m) => m.PartnerForm),
      title: '編輯合作廠商',
    },
    {
      path: 'courses',
      loadComponent: () =>
        import('@features/courses/course-list/course-list').then((m) => m.CourseList),
      title: '課程 Course',
    },
    {
      path: 'courses/new',
      loadComponent: () =>
        import('@features/courses/course-form/course-form').then((m) => m.CourseForm),
      title: '新增課程',
    },
    {
      // Must stay below 'courses/new' or /courses/new binds id = 'new'.
      path: 'courses/:id',
      loadComponent: () =>
        import('@features/courses/course-detail/course-detail').then((m) => m.CourseDetail),
      title: '檢視課程',
    },
    {
      path: 'courses/:id/edit',
      loadComponent: () =>
        import('@features/courses/course-form/course-form').then((m) => m.CourseForm),
      title: '編輯課程',
    },
    {
      path: 'course-groups',
      loadComponent: () =>
        import('@features/course-groups/course-group-list/course-group-list').then(
          (m) => m.CourseGroupList,
        ),
      title: '課程群組 CourseGroup',
    },
    {
      path: 'course-groups/new',
      loadComponent: () =>
        import('@features/course-groups/course-group-form/course-group-form').then(
          (m) => m.CourseGroupForm,
        ),
      title: '新增課程群組',
    },
    {
      // Must stay below 'course-groups/new' or /course-groups/new binds id = 'new'.
      path: 'course-groups/:id',
      loadComponent: () =>
        import('@features/course-groups/course-group-detail/course-group-detail').then(
          (m) => m.CourseGroupDetail,
        ),
      title: '檢視課程群組',
    },
    {
      path: 'course-groups/:id/edit',
      loadComponent: () =>
        import('@features/course-groups/course-group-form/course-group-form').then(
          (m) => m.CourseGroupForm,
        ),
      title: '編輯課程群組',
    },
    {
      // Single-page board — inline edit/new forms, so no /new or /:id child routes.
      path: 'featured-promo-items',
      loadComponent: () =>
        import('@features/featured-promo-items/featured-promo-item-list/featured-promo-item-list').then(
          (m) => m.FeaturedPromoItemList,
        ),
      title: '上稿作業 FeaturedPromoItem',
    },
    { path: '**', redirectTo: 'approles' },
  ];
}
