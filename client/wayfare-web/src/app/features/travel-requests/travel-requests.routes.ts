import { Routes } from '@angular/router';

export const TRAVEL_REQUEST_ROUTES: Routes = [
  {
    path: '',
    data: { title: 'My trips', mode: 'mine' },
    loadComponent: () => import('./travel-request-list.component').then((m) => m.TravelRequestListComponent),
  },
  {
    path: 'new',
    data: { title: 'New trip' },
    loadComponent: () => import('./travel-request-form.component').then((m) => m.TravelRequestFormComponent),
  },
  {
    path: ':id/edit',
    data: { title: 'Edit trip' },
    loadComponent: () => import('./travel-request-form.component').then((m) => m.TravelRequestFormComponent),
  },
  {
    path: ':id',
    data: { title: 'Trip details' },
    loadComponent: () => import('./travel-request-detail.component').then((m) => m.TravelRequestDetailComponent),
  },
];