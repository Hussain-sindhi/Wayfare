import { Routes } from '@angular/router';

export const EXPENSE_ROUTES: Routes = [
  {
    path: '',
    data: { title: 'Expenses' },
    loadComponent: () => import('./expense-list.component').then((m) => m.ExpenseListComponent),
  },
  {
    path: ':id',
    data: { title: 'Expense claim' },
    loadComponent: () => import('./expense-detail.component').then((m) => m.ExpenseDetailComponent),
  },
];
