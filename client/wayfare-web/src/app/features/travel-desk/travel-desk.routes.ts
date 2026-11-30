import { Routes } from '@angular/router';

export const TRAVEL_DESK_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () => import('./travel-desk.component').then((m) => m.TravelDeskComponent),
  },
];
