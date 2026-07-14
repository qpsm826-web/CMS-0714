import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'approles' },
  {
    path: 'approles',
    loadComponent: () =>
      import('@features/approles/approle-list/approle-list').then((m) => m.AppRoleList),
    title: '角色 AppRole',
  },
  {
    path: 'approles/new',
    loadComponent: () =>
      import('@features/approles/approle-form/approle-form').then((m) => m.AppRoleForm),
    title: '新增角色',
  },
  {
    // Must stay below 'approles/new' — roleId is a free-form string PK.
    path: 'approles/:id',
    loadComponent: () =>
      import('@features/approles/approle-detail/approle-detail').then((m) => m.AppRoleDetail),
    title: '檢視角色',
  },
  {
    path: 'approles/:id/edit',
    loadComponent: () =>
      import('@features/approles/approle-form/approle-form').then((m) => m.AppRoleForm),
    title: '編輯角色',
  },
  { path: '**', redirectTo: 'approles' },
];
