import { Routes } from '@angular/router';

export const SUPPORT_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () => import('./support-list.component').then((m) => m.SupportListComponent),
  },
  {
    path: ':id',
    loadComponent: () => import('./support-detail.component').then((m) => m.SupportDetailComponent),
  },
];
