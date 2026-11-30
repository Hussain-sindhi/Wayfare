import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Subject, catchError, of, switchMap, tap } from 'rxjs';

import { PagedResult } from '../../core/models';
import { humanize } from '../../shared/format';
import { MoneyPipe } from '../../shared/money.pipe';
import { StatusBadgeComponent } from '../../shared/status-badge.component';
import { REQUEST_STATUSES, RequestStatus, TravelRequest } from './travel-request.models';
import { TravelRequestService } from './travel-request.service';

@Component({
  selector: 'wf-travel-request-list',
  imports: [
    RouterLink,
    DatePipe,
    MatButtonModule,
    MatIconModule,
    MatPaginatorModule,
    MatTooltipModule,
    StatusBadgeComponent,
    MoneyPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './travel-request-list.component.html',
  styleUrl: './travel-request-list.component.scss',
})
export class TravelRequestListComponent {
  private readonly service = inject(TravelRequestService);

  protected readonly isTeam = inject(ActivatedRoute).snapshot.data['mode'] === 'team';
  // Other people's drafts are private, so the team view has no Draft filter.
  protected readonly filters: (RequestStatus | null)[] = [
    null,
    ...REQUEST_STATUSES.filter((s) => !(this.isTeam && s === 'Draft')),
  ];

  protected readonly status = signal<RequestStatus | null>(null);
  protected readonly page = signal(0);
  protected readonly pageSize = signal(10);
  protected readonly result = signal<PagedResult<TravelRequest> | null>(null);
  protected readonly loading = signal(true);
  protected readonly failed = signal(false);
  protected readonly skeletons = [1, 2, 3];

  protected readonly humanize = humanize;

  private readonly reload$ = new Subject<void>();

  constructor() {
    // switchMap drops a slow earlier response if a newer request was started.
    this.reload$
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.failed.set(false);
        }),
        switchMap(() =>
          this.fetch().pipe(
            catchError(() => {
              this.failed.set(true);
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((result) => {
        this.loading.set(false);
        if (result) this.result.set(result);
      });

    this.reload$.next();
  }

  protected setFilter(status: RequestStatus | null): void {
    if (this.status() === status) return;
    this.status.set(status);
    this.page.set(0);
    this.reload$.next();
  }

  protected onPage(event: PageEvent): void {
    this.page.set(event.pageIndex);
    this.pageSize.set(event.pageSize);
    this.reload$.next();
  }

  protected retry(): void {
    this.reload$.next();
  }

  private fetch() {
    const query = { status: this.status(), page: this.page() + 1, pageSize: this.pageSize() };
    return this.isTeam ? this.service.team(query) : this.service.mine(query);
  }
}