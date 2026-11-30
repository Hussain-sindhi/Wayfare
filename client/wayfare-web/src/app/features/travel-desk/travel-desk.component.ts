import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTabsModule } from '@angular/material/tabs';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { Subject, catchError, filter, finalize, of, switchMap, tap } from 'rxjs';

import { getErrorMessage } from '../../core/api-error';
import { PagedResult } from '../../core/models';
import { NotifyService } from '../../core/notify.service';
import { ConfirmService } from '../../shared/confirm.service';
import { MoneyPipe } from '../../shared/money.pipe';
import { StatusBadgeComponent } from '../../shared/status-badge.component';
import { TravelRequest } from '../travel-requests/travel-request.models';
import { BookingSegmentsComponent, SegmentBookingSave } from './booking-segments.component';
import { allSegmentsBooked, daysUntilStart, isTripEnded, TravelDeskStatus } from './travel-desk.models';
import { TravelDeskService } from './travel-desk.service';

interface QueueState {
  result: PagedResult<TravelRequest> | null;
  page: number;
  pageSize: number;
  loading: boolean;
  failed: boolean;
}

@Component({
  selector: 'wf-travel-desk',
  imports: [
    DatePipe,
    RouterLink,
    MatButtonModule,
    MatExpansionModule,
    MatIconModule,
    MatPaginatorModule,
    MatProgressSpinnerModule,
    MatTabsModule,
    MatTooltipModule,
    StatusBadgeComponent,
    MoneyPipe,
    BookingSegmentsComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './travel-desk.component.html',
  styleUrl: './travel-desk.component.scss',
})
export class TravelDeskComponent {
  private readonly service = inject(TravelDeskService);
  private readonly confirm = inject(ConfirmService);
  private readonly notify = inject(NotifyService);

  protected readonly toBook = signal<QueueState>({ result: null, page: 0, pageSize: 10, loading: true, failed: false });
  protected readonly booked = signal<QueueState>({ result: null, page: 0, pageSize: 10, loading: true, failed: false });
  protected readonly completed = signal<QueueState>({ result: null, page: 0, pageSize: 10, loading: true, failed: false });

  protected readonly savingSegmentId = signal<number | null>(null);
  protected readonly busyRequestId = signal<number | null>(null);
  protected readonly actionError = signal<string | null>(null);
  protected readonly skeletons = [1, 2, 3];

  protected readonly reloadToBook$ = new Subject<void>();
  protected readonly reloadBooked$ = new Subject<void>();
  protected readonly reloadCompleted$ = new Subject<void>();

  protected readonly allSegmentsBooked = allSegmentsBooked;
  protected readonly isTripEnded = isTripEnded;

  constructor() {
    this.wireQueue('Approved', this.toBook, this.reloadToBook$);
    this.wireQueue('ItineraryRecorded', this.booked, this.reloadBooked$);
    this.wireQueue('Completed', this.completed, this.reloadCompleted$);

    this.reloadToBook$.next();
    this.reloadBooked$.next();
    this.reloadCompleted$.next();
  }

  private wireQueue(
    status: TravelDeskStatus,
    state: ReturnType<typeof signal<QueueState>>,
    reload$: Subject<void>,
  ): void {
    reload$
      .pipe(
        tap(() => state.update((s) => ({ ...s, loading: true, failed: false }))),
        switchMap(() => {
          const cur = state();
          return this.service.queue({ status, page: cur.page + 1, pageSize: cur.pageSize }).pipe(
            catchError(() => {
              state.update((s) => ({ ...s, failed: true }));
              return of(null);
            }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((res) => {
        state.update((s) => ({ ...s, loading: false, result: res ?? s.result }));
      });
  }

  protected onPage(status: TravelDeskStatus, event: PageEvent): void {
    const map: Record<TravelDeskStatus, [ReturnType<typeof signal<QueueState>>, Subject<void>]> = {
      Approved: [this.toBook, this.reloadToBook$],
      ItineraryRecorded: [this.booked, this.reloadBooked$],
      Completed: [this.completed, this.reloadCompleted$],
    };
    const [state, reload$] = map[status];
    state.update((s) => ({ ...s, page: event.pageIndex, pageSize: event.pageSize }));
    reload$.next();
  }

  protected urgencyLabel(startDate: string): string {
    const days = daysUntilStart(startDate);
    if (days <= 0) return 'Started';
    if (days === 1) return 'Starts in 1 day';
    return `Starts in ${days} days`;
  }

  protected isUrgent(startDate: string): boolean {
    return daysUntilStart(startDate) <= 3;
  }

  protected onSaveBooking(req: TravelRequest, save: SegmentBookingSave): void {
    this.savingSegmentId.set(save.segmentId);
    this.actionError.set(null);
    this.service
      .saveBooking(req.id, save.segmentId, save.bookingReference)
      .pipe(finalize(() => this.savingSegmentId.set(null)))
      .subscribe({
        next: (updated) => {
          this.replaceInQueues(updated);
          this.notify.success('Booking reference saved.');
        },
        error: (err) => {
          const msg = getErrorMessage(err);
          this.actionError.set(msg);
          this.notify.error(msg);
        },
      });
  }

  protected markRecorded(req: TravelRequest, event: Event): void {
    event.stopPropagation();
    if (!allSegmentsBooked(req)) return;

    this.confirm
      .confirm({
        title: `Mark ${req.requestNumber} itinerary recorded?`,
        message: 'Confirm that all travel bookings for this trip are complete.',
        confirmText: 'Mark recorded',
      })
      .pipe(
        filter(Boolean),
        tap(() => {
          this.busyRequestId.set(req.id);
          this.actionError.set(null);
        }),
        switchMap(() =>
          this.service.markRecorded(req.id).pipe(finalize(() => this.busyRequestId.set(null))),
        ),
      )
      .subscribe({
        next: () => {
          this.notify.success(`${req.requestNumber} moved to Booked.`);
          this.reloadToBook$.next();
          this.reloadBooked$.next();
        },
        error: (err) => {
          const msg = getErrorMessage(err);
          this.actionError.set(msg);
          this.notify.error(msg);
        },
      });
  }

  protected markCompleted(req: TravelRequest, event: Event): void {
    event.stopPropagation();
    if (!isTripEnded(req.endDate)) return;

    this.confirm
      .confirm({
        title: `Mark ${req.requestNumber} completed?`,
        message: 'This marks the trip as finished.',
        confirmText: 'Mark completed',
      })
      .pipe(
        filter(Boolean),
        tap(() => {
          this.busyRequestId.set(req.id);
          this.actionError.set(null);
        }),
        switchMap(() =>
          this.service.complete(req.id).pipe(finalize(() => this.busyRequestId.set(null))),
        ),
      )
      .subscribe({
        next: () => {
          this.notify.success(`${req.requestNumber} marked completed.`);
          this.reloadBooked$.next();
          this.reloadCompleted$.next();
        },
        error: (err) => {
          const msg = getErrorMessage(err);
          this.actionError.set(msg);
          this.notify.error(msg);
        },
      });
  }

  private replaceInQueues(updated: TravelRequest): void {
    for (const q of [this.toBook, this.booked]) {
      q.update((s) => {
        if (!s.result) return s;
        const idx = s.result.items.findIndex((item) => item.id === updated.id);
        if (idx === -1) return s;
        const items = [...s.result.items];
        items[idx] = updated;
        return { ...s, result: { ...s.result, items } };
      });
    }
  }
}
