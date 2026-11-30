import { Routes } from '@angular/router';

import { authGuard, guestGuard, roleGuard } from './core/guards';
import { Access } from './core/roles';

// Pages built in later parts use this until their real screen exists.
const comingSoon = () => import('./shared/placeholder.component').then((m) => m.PlaceholderComponent);

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/login.component').then((m) => m.LoginComponent),
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layout/shell.component').then((m) => m.ShellComponent),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        data: { title: 'Dashboard' },
        loadComponent: () => import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
      },
           {
        path: 'travel-requests',
        loadChildren: () => import('./features/travel-requests/travel-requests.routes').then((m) => m.TRAVEL_REQUEST_ROUTES),
      },
      {
        path: 'team',
        canActivate: [roleGuard],
        data: { title: 'Team trips', roles: Access.team, mode: 'team' },
        loadComponent: () =>
          import('./features/travel-requests/travel-request-list.component').then((m) => m.TravelRequestListComponent),
      },
      {
        path: 'approvals',
        canActivate: [roleGuard],
        data: { title: 'Approvals', roles: Access.approvals },
        loadComponent: () =>
          import('./features/approvals/approvals-inbox.component').then((m) => m.ApprovalsInboxComponent),
      },
      {
        path: 'expenses',
        loadChildren: () => import('./features/expenses/expenses.routes').then((m) => m.EXPENSE_ROUTES),
      },
      {
        path: 'finance',
        canActivate: [roleGuard],
        data: { title: 'Finance', roles: Access.finance },
        loadChildren: () => import('./features/finance/finance.routes').then((m) => m.FINANCE_ROUTES),
      },
      {
        path: 'travel-desk',
        canActivate: [roleGuard],
        data: { title: 'Travel desk', roles: Access.travelDesk },
        loadChildren: () => import('./features/travel-desk/travel-desk.routes').then((m) => m.TRAVEL_DESK_ROUTES),
      },
      {
        path: 'support',
        data: { title: 'Support' },
        loadChildren: () => import('./features/support/support.routes').then((m) => m.SUPPORT_ROUTES),
      },
      {
        path: 'reports',
        canActivate: [roleGuard],
        data: { title: 'Reports', roles: Access.reports, blurb: 'Spend, policy violations and pending reimbursements.' },
        loadComponent: comingSoon,
      },
      {
        path: 'admin',
        canActivate: [roleGuard],
        data: { title: 'Admin', roles: Access.admin, blurb: 'Users, departments, policies and the audit log.' },
        loadComponent: comingSoon,
      },
    ],
  },
  { path: '**', redirectTo: '' },
];