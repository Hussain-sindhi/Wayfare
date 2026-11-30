import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Subject, catchError, finalize, forkJoin, of, switchMap, tap } from 'rxjs';

import { getErrorMessage } from '../../core/api-error';
import { PagedResult } from '../../core/models';
import { NotifyService } from '../../core/notify.service';
import { humanize } from '../../shared/format';
import { MoneyPipe } from '../../shared/money.pipe';
import { StatusBadgeComponent } from '../../shared/status-badge.component';
import { UtcPipe } from '../../shared/utc.pipe';
import { TravelRequest } from '../travel-requests/travel-request.models';
import { TravelRequestService } from '../travel-requests/travel-request.service';
import { CLAIM_STATUSES, ClaimStatus, ExpenseClaim } from './expense.models';
import { ExpenseService } from './expense.service';

@Component({
  selector: 'wf-expense-list',
  imports: [
    RouterLink,
    DatePipe,
    FormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatPaginatorModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatTooltipModule,
    StatusBadgeComponent,
    MoneyPipe,
    UtcPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './expense-list.component.html',
  styleUrl: './expense-list.component.scss',
})
export class ExpenseListComponent {
  private readonly service = inject(ExpenseService);
  private readonly tripService = inject(TravelRequestService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly notify = inject(NotifyService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly filters: (ClaimStatus | null)[] = [null, ...CLAIM_STATUSES];
  protected readonly status = signal<ClaimStatus | null>(null);
  protected readonly page = signal(0);
  protected readonly pageSize = signal(10);
  protected readonly result = signal<PagedResult<ExpenseClaim> | null>(null);
  protected readonly loading = signal(true);
  protected readonly failed = signal(false);
  protected readonly skeletons = [1, 2, 3];

  // Start-a-claim picker state
  protected readonly pickerOpen = signal(false);
  protected readonly loadingEligible = signal(false);
  protected readonly eligibleError = signal<string | null>(null);
  protected readonly claimableTrips = signal<TravelRequest[]>([]);
  protected readonly selectedTripId = signal<number | null>(null);
  protected readonly prefillNote = signal<{ text: string; claimId?: number } | null>(null);
  protected readonly creating = signal(false);

  protected readonly hasEligibleTrips = computed(() => this.claimableTrips().length > 0);
  protected readonly humanize = humanize;

  private readonly reload$ = new Subject<void>();
  private readonly requestedTripId: number | null;

  constructor() {
    const rawTripId = Number(this.route.snapshot.queryParamMap.get('tripId'));
    this.requestedTripId = Number.isFinite(rawTripId) && rawTripId > 0 ? rawTripId : null;

    this.reload$
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.failed.set(false);
        }),
        switchMap(() =>
          this.service.mine({ status: this.status(), page: this.page() + 1, pageSize: this.pageSize() }).pipe(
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

    if (this.requestedTripId) {
      this.openPicker(this.requestedTripId);
    }
  }

  protected setFilter(status: ClaimStatus | null): void {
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

  protected togglePicker(): void {
    if (this.pickerOpen()) {
      this.pickerOpen.set(false);
      this.prefillNote.set(null);
      return;
    }
    this.openPicker(null);
  }

  protected openPicker(preselectTripId: number | null): void {
    this.pickerOpen.set(true);
    this.loadingEligible.set(true);
    this.eligibleError.set(null);
    this.prefillNote.set(null);

    forkJoin({
      approved: this.tripService.mine({ status: 'Approved', page: 1, pageSize: 50 }),
      itinerary: this.tripService.mine({ status: 'ItineraryRecorded', page: 1, pageSize: 50 }),
      completed: this.tripService.mine({ status: 'Completed', page: 1, pageSize: 50 }),
      claims: this.service.mine({ status: null, page: 1, pageSize: 50 }),
    })
      .pipe(
        finalize(() => this.loadingEligible.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ approved, itinerary, completed, claims }) => {
          const allTrips = [...approved.items, ...itinerary.items, ...completed.items];
          const activeByTripId = new Map<number, ExpenseClaim>();
          for (const claim of claims.items) {
            if (claim.status !== 'Rejected') {
              activeByTripId.set(claim.travelRequestId, claim);
            }
          }

          const eligible = allTrips
            .filter((trip) => !activeByTripId.has(trip.id))
            .sort((a, b) => b.startDate.localeCompare(a.startDate) || b.id - a.id);

          this.claimableTrips.set(eligible);

          if (preselectTripId) {
            const match = eligible.find((t) => t.id === preselectTripId);
            const existingClaim = activeByTripId.get(preselectTripId);
            if (match) {
              this.selectedTripId.set(match.id);
            } else if (existingClaim) {
              this.selectedTripId.set(null);
              this.prefillNote.set({
                text: `That trip already has an active claim (${existingClaim.claimNumber}).`,
                claimId: existingClaim.id,
              });
            } else {
              this.selectedTripId.set(null);
              this.prefillNote.set({
                text: 'Only your approved trips without an active claim can start a new claim.',
              });
            }
          } else {
            this.selectedTripId.set(eligible[0]?.id ?? null);
          }
        },
        error: (err) => this.eligibleError.set(getErrorMessage(err, 'Could not load eligible trips.')),
      });
  }

  protected startClaim(): void {
    const tripId = this.selectedTripId();
    if (!tripId || this.creating()) return;

    this.creating.set(true);
    this.service
      .create(tripId)
      .pipe(finalize(() => this.creating.set(false)))
      .subscribe({
        next: (claim) => {
          this.notify.success(`${claim.claimNumber} created`);
          void this.router.navigate(['/expenses', claim.id]);
        },
        error: (err) => this.notify.error(getErrorMessage(err)),
      });
  }
}
