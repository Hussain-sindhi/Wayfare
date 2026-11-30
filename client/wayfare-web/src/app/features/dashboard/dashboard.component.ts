import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { Observable, catchError, forkJoin, map, of } from 'rxjs';

import { environment } from '../../../environments/environment';
import { AuthService } from '../../core/auth.service';
import { PagedResult } from '../../core/models';
import { Access } from '../../core/roles';
import { CountUpComponent } from '../../shared/count-up.component';

interface WidgetDef {
  key: string;
  label: string;
  hint: string;
  icon: string;
  link: string;
  roles?: readonly string[];
  load: () => Observable<number>;
}

interface WidgetState {
  loading: boolean;
  value: number | null;   // null = could not be loaded
}

@Component({
  selector: 'wf-dashboard',
  imports: [RouterLink, MatButtonModule, MatIconModule, CountUpComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
})
export class DashboardComponent {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly api = environment.apiUrl;

  protected readonly today = new Date().toLocaleDateString(undefined, {
    weekday: 'long',
    day: 'numeric',
    month: 'long',
  });
  protected readonly roles = this.auth.roles;
  protected readonly firstName = computed(() => (this.auth.user()?.name ?? '').split(' ')[0]);
  protected readonly greeting = computed(() => {
    const hour = new Date().getHours();
    return hour < 12 ? 'Good morning' : hour < 17 ? 'Good afternoon' : 'Good evening';
  });

  private readonly allWidgets: WidgetDef[] = [
    {
      key: 'trips',
      label: 'My trips',
      hint: 'Travel requests you have raised',
      icon: 'luggage',
      link: '/travel-requests',
      load: () => this.count('/travel-requests/mine?pageSize=1'),
    },
    {
      key: 'approvals',
      label: 'Awaiting my approval',
      hint: 'Trips and claims that need your decision',
      icon: 'task_alt',
      link: '/approvals',
      roles: Access.approvals,
      load: () =>
        forkJoin([
          this.http.get<unknown[]>(`${this.api}/pending-approvals`),
          this.http.get<unknown[]>(`${this.api}/claims/pending-approvals`),
        ]).pipe(map(([trips, claims]) => trips.length + claims.length)),
    },
    {
      key: 'claims',
      label: 'My expense claims',
      hint: 'Claims you have started or submitted',
      icon: 'receipt_long',
      link: '/expenses',
      load: () => this.count('/claims/mine?pageSize=1'),
    },
    {
      key: 'finance',
      label: 'Claims in finance review',
      hint: 'Waiting for your review',
      icon: 'payments',
      link: '/finance',
      roles: Access.finance,
      load: () => this.count('/claims/finance-queue?pageSize=1'),
    },
    {
      key: 'bookings',
      label: 'Trips to book',
      hint: 'Approved trips waiting for bookings',
      icon: 'travel_explore',
      link: '/travel-desk',
      roles: Access.travelDesk,
      load: () => this.count('/travel-desk/queue?pageSize=1'),
    },
    {
      key: 'tickets',
      label: 'Open tickets',
      hint: 'Support requests that need attention',
      icon: 'support_agent',
      link: '/support',
      roles: Access.admin,
      load: () => this.count('/tickets?status=Open&pageSize=1'),
    },
  ];

  protected readonly widgets = computed(() =>
    this.allWidgets.filter((widget) => this.auth.hasAnyRole(...(widget.roles ?? []))),
  );

  private readonly states = signal<Record<string, WidgetState>>({});

  constructor() {
    for (const widget of this.widgets()) {
      widget
        .load()
        .pipe(
          catchError(() => of(null)),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe((value) =>
          this.states.update((current) => ({ ...current, [widget.key]: { loading: false, value } })),
        );
    }
  }

  protected stateOf(key: string): WidgetState {
    return this.states()[key] ?? { loading: true, value: null };
  }

  private count(path: string): Observable<number> {
    return this.http.get<PagedResult<unknown>>(`${this.api}${path}`).pipe(map((result) => result.totalCount));
  }
}