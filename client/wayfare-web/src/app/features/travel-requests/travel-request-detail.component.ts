import { DatePipe, Location } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Observable, catchError, filter, finalize, map, of, switchMap, tap } from 'rxjs';

import { getErrorMessage } from '../../core/api-error';
import { AuthService } from '../../core/auth.service';
import { NotifyService } from '../../core/notify.service';
import { ConfirmService } from '../../shared/confirm.service';
import { MoneyPipe } from '../../shared/money.pipe';
import { StatusBadgeComponent } from '../../shared/status-badge.component';
import { UtcPipe } from '../../shared/utc.pipe';
import { ApprovalTimelineComponent } from './approval-timeline.component';
import { SegmentListComponent } from './segment-list.component';
import { RequestStatus, TravelRequest } from './travel-request.models';
import { TravelRequestService } from './travel-request.service';

const CANCELLABLE: RequestStatus[] = ['Draft', 'InApproval', 'Approved'];
const CLAIMABLE: RequestStatus[] = ['Approved', 'ItineraryRecorded', 'Completed'];

@Component({
  selector: 'wf-travel-request-detail',
  imports: [
    RouterLink,
    DatePipe,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
    StatusBadgeComponent,
    SegmentListComponent,
    ApprovalTimelineComponent,
    MoneyPipe,
    UtcPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './travel-request-detail.component.html',
  styleUrl: './travel-request-detail.component.scss',
})
export class TravelRequestDetailComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly service = inject(TravelRequestService);
  private readonly auth = inject(AuthService);
  private readonly notify = inject(NotifyService);
  private readonly confirm = inject(ConfirmService);
  private readonly location = inject(Location);

  protected readonly request = signal<TravelRequest | null>(null);
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);
  protected readonly busy = signal(false);

  protected readonly isOwner = computed(() => this.request()?.employeeId === this.auth.user()?.id);
  protected readonly violations = computed(() =>
    (this.request()?.violationNotes ?? '').split(' | ').filter((v) => v.trim().length > 0),
  );
  protected readonly canEdit = computed(() => this.isOwner() && this.request()?.status === 'Draft');
  protected readonly canSubmit = computed(() => this.canEdit() && (this.request()?.segments.length ?? 0) > 0);
  protected readonly canCancel = computed(() => this.isOwner() && CANCELLABLE.includes(this.request()?.status as RequestStatus));
  protected readonly canClaim = computed(() => this.isOwner() && CLAIMABLE.includes(this.request()?.status as RequestStatus));

  constructor() {
    this.route.paramMap
      .pipe(
        map((params) => Number(params.get('id'))),
        tap(() => {
          this.loading.set(true);
          this.failure.set(null);
        }),
        switchMap((id) =>
          this.service.get(id).pipe(
            catchError((err) => {
              this.failure.set(getErrorMessage(err, 'This trip could not be loaded.'));
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((request) => {
        this.loading.set(false);
        this.request.set(request);
      });
  }

  protected back(): void {
    this.location.back();
  }

  protected submit(): void {
    const request = this.request();
    if (!request) return;

    this.run(
      this.confirm.confirm({
        title: 'Submit for approval?',
        message: 'Policy checks run now and the approval chain is created. You will not be able to edit the request afterwards.',
        confirmText: 'Submit',
      }),
      () => this.service.submit(request.id),
      `${request.requestNumber} was submitted for approval`,
    );
  }

  protected cancel(): void {
    const request = this.request();
    if (!request) return;

    this.run(
      this.confirm.confirm({
        title: 'Cancel this request?',
        message: 'Any pending approvals will be skipped. This cannot be undone.',
        confirmText: 'Cancel request',
        cancelText: 'Keep it',
        destructive: true,
      }),
      () => this.service.cancel(request.id),
      `${request.requestNumber} was cancelled`,
    );
  }

  private run(confirmed$: Observable<boolean>, action: () => Observable<TravelRequest>, successMessage: string): void {
    confirmed$
      .pipe(
        filter((ok) => ok),
        tap(() => this.busy.set(true)),
        switchMap(() => action().pipe(finalize(() => this.busy.set(false)))),
      )
      .subscribe({
        next: (updated) => {
          this.request.set(updated);
          this.notify.success(successMessage);
        },
        error: (err) => this.notify.error(getErrorMessage(err)),
      });
  }
}