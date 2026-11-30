import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { routes } from '../app.routes';
import { AuthService } from './auth.service';
import { roleGuard } from './guards';
import { Access, Roles } from './roles';
import { DashboardComponent } from '../features/dashboard/dashboard.component';
import { NAV_ITEMS } from '../layout/nav';

function navFor(...roles: string[]): string[] {
  return NAV_ITEMS.filter((item) => !item.roles?.length || item.roles.some((r) => roles.includes(r))).map(
    (item) => item.label,
  );
}

describe('Roles and access control', () => {
  it('defines exactly the four backend roles', () => {
    expect(Object.values(Roles)).toEqual(['Employee', 'Manager', 'Finance', 'Admin']);
  });

  it('shows the exact expected sidebar items per role', () => {
    expect(navFor(Roles.Employee)).toEqual(['Dashboard', 'My trips', 'Expenses', 'Support']);
    expect(navFor(Roles.Manager)).toEqual(['Dashboard', 'My trips', 'Team trips', 'Approvals', 'Expenses', 'Support']);
    expect(navFor(Roles.Finance)).toEqual(['Dashboard', 'My trips', 'Expenses', 'Finance', 'Support', 'Reports']);
    expect(navFor(Roles.Admin)).toEqual([
      'Dashboard',
      'My trips',
      'Team trips',
      'Approvals',
      'Expenses',
      'Travel desk',
      'Support',
      'Reports',
      'Admin',
    ]);
  });

  it('guards protected shell routes using the Access table', () => {
    const shell = routes.find((r) => r.path === '');
    const children = shell?.children ?? [];
    const byPath = (path: string) => children.find((c) => c.path === path);

    expect(byPath('team')?.canActivate).toEqual([roleGuard]);
    expect(byPath('team')?.data?.['roles']).toEqual(Access.team);

    expect(byPath('approvals')?.canActivate).toEqual([roleGuard]);
    expect(byPath('approvals')?.data?.['roles']).toEqual(Access.approvals);

    expect(byPath('finance')?.canActivate).toEqual([roleGuard]);
    expect(byPath('finance')?.data?.['roles']).toEqual(Access.finance);

    expect(byPath('travel-desk')?.canActivate).toEqual([roleGuard]);
    expect(byPath('travel-desk')?.data?.['roles']).toEqual(Access.travelDesk);

    expect(byPath('reports')?.canActivate).toEqual([roleGuard]);
    expect(byPath('reports')?.data?.['roles']).toEqual(Access.reports);

    expect(byPath('admin')?.canActivate).toEqual([roleGuard]);
    expect(byPath('admin')?.data?.['roles']).toEqual(Access.admin);
  });

  it.each([
    { role: Roles.Employee, expected: ['My trips', 'My expense claims'] },
    { role: Roles.Manager, expected: ['My trips', 'Awaiting my approval', 'My expense claims'] },
    { role: Roles.Finance, expected: ['My trips', 'My expense claims', 'Claims in finance review'] },
    {
      role: Roles.Admin,
      expected: ['My trips', 'Awaiting my approval', 'My expense claims', 'Trips to book', 'Open tickets'],
    },
  ])('shows the expected dashboard widgets for $role', async ({ role, expected }) => {
    const userSignal = signal({ id: 1, name: 'Test User', email: 'test@wayfare.local', roles: [role] });
    const rolesSignal = signal([role]);

    await TestBed.configureTestingModule({
      imports: [DashboardComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: AuthService,
          useValue: {
            user: userSignal.asReadonly(),
            roles: rolesSignal.asReadonly(),
            hasAnyRole: (...allowed: string[]) => allowed.length === 0 || allowed.includes(role),
          },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(DashboardComponent);
    fixture.detectChanges();

    const httpMock = TestBed.inject(HttpTestingController);
    for (const req of httpMock.match(() => true)) {
      req.flush(req.request.url.includes('pending-approvals') ? [] : { totalCount: 0, items: [] });
    }

    const labels = Array.from(fixture.nativeElement.querySelectorAll('.stat__label') as NodeListOf<HTMLElement>).map(
      (el) => el.textContent?.trim(),
    );
    expect(labels).toEqual(expected);
  });
});
