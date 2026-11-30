import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTabsModule } from '@angular/material/tabs';
import { RouterLink } from '@angular/router';
import { Observable, Subject, catchError, filter, finalize, forkJoin, of, switchMap, tap } from 'rxjs';

import { getErrorMessage } from '../../core/api-error';
import { NotifyService } from '../../core/notify.service';
import { DecisionChoice, DecisionDialogComponent, DecisionDialogResult } from '../../shared/decision-dialog.component';
import { asUtc, humanize } from '../../shared/format';
import { MoneyPipe } from '../../shared/money.pipe';
import { StatusBadgeComponent } from '../../shared/status-badge.component';
import { UtcPipe } from '../../shared/utc.pipe';
import { ClaimItemsListComponent } from '../expenses/claim-items-list.component';
import { PendingClaimApproval, PendingTripApproval } from '../expenses/expense.models';
import { ApprovalTimelineComponent } from '../travel-requests/approval-timeline.component';
import { SegmentListComponent } from '../travel-requests/segment-list.component';
import { ApprovalService } from './approval.service';

@Component({
  selector: 'wf-approvals-inbox',
  imports: [
    RouterLink,
    DatePipe,
    MatButtonModule,
    MatExpansionModule,
    MatIconModule,
    MatProgressSpinnerModule,
    MatTabsModule,
    StatusBadgeComponent,
    SegmentListComponent,
    ClaimItemsListComponent,
    ApprovalTimelineComponent,
    MoneyPipe,
    UtcPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './approvals-inbox.component.html',
  styleUrl: './approvals-inbox.component.scss',
})
export class ApprovalsInboxComponent {
  private readonly service = inject(ApprovalService);
  private readonly dialog = inject(MatDialog);
  private readonly notify = inject(NotifyService);

  protected readonly trips = signal<PendingTripApproval[]>([]);
  protected readonly claims = signal<PendingClaimApproval[]>([]);
  protected readonly loading = signal(true);
  protected readonly failed = signal(false);
  protected readonly decidingStepId = signal<number | null>(null);
  protected readonly skeletons = [1, 2];

  protected readonly humanize = humanize;
  private readonly reload$ = new Subject<void>();

  constructor() {
    this.reload$
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.failed.set(false);
        }),
        switchMap(() =>
          forkJoin({
            trips: this.service.pendingTrips(),
            claims: this.service.pendingClaims(),
          }).pipe(
            catchError(() => {
              this.failed.set(true);
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((res) => {
        this.loading.set(false);
        if (res) {
          this.trips.set(res.trips);
          this.claims.set(res.claims);
        }
      });

    this.reload$.next();
  }

  protected refresh(): void {
    this.reload$.next();
  }

  protected isOverdue(dueAt: string | null): boolean {
    if (!dueAt) return false;
    const utc = asUtc(dueAt);
    return utc ? Date.parse(utc) < Date.now() : false;
  }

  protected violationLines(notes: string | null): string[] {
    return (notes ?? '').split(' | ').filter((v) => v.trim().length > 0);
  }

  protected decideTrip(item: PendingTripApproval, decision: DecisionChoice, event: Event): void {
    event.stopPropagation();
    this.openDecision(
      {
        title: `${decision === 'Approved' ? 'Approve' : 'Reject'} ${item.request.requestNumber}?`,
        subject: `${item.employeeName} · ${item.request.fromCity} → ${item.request.toCity}`,
        decision,
        hint: item.request.hasPolicyViolation ? 'Note: policy violations were flagged on this trip.' : undefined,
      },
      item.stepId,
      (res) =>
        this.service.decideTripStep(item.stepId, res).pipe(
          tap(() => {
            this.trips.update((list) => list.filter((x) => x.stepId !== item.stepId));
            this.notify.success(`${item.request.requestNumber} ${decision === 'Approved' ? 'approved' : 'rejected'}`);
          }),
        ),
    );
  }

  protected decideClaim(item: PendingClaimApproval, decision: DecisionChoice, event: Event): void {
    event.stopPropagation();
    this.openDecision(
      {
        title: `${decision === 'Approved' ? 'Approve' : 'Reject'} ${item.claim.claimNumber}?`,
        subject: `${item.employeeName} · Net payable ₹${item.claim.netPayable.toLocaleString('en-IN')}`,
        decision,
        hint: item.claim.hasPolicyViolation ? 'Note: policy violations were flagged on this claim.' : undefined,
      },
      item.stepId,
      (res) =>
        this.service.decideClaimStep(item.stepId, res).pipe(
          tap(() => {
            this.claims.update((list) => list.filter((x) => x.stepId !== item.stepId));
            this.notify.success(`${item.claim.claimNumber} ${decision === 'Approved' ? 'approved' : 'rejected'}`);
          }),
        ),
    );
  }

  private openDecision(
    data: { title: string; subject: string; decision: DecisionChoice; hint?: string },
    stepId: number,
    execute: (res: DecisionDialogResult) => Observable<unknown>,
  ): void {
    this.dialog
      .open<DecisionDialogComponent, typeof data, DecisionDialogResult | null>(DecisionDialogComponent, {
        data,
        autoFocus: false,
      })
      .afterClosed()
      .pipe(
        filter((result): result is DecisionDialogResult => !!result),
        tap(() => this.decidingStepId.set(stepId)),
        switchMap((result) => execute(result).pipe(finalize(() => this.decidingStepId.set(null)))),
      )
      .subscribe({
        error: (err) => {
          this.notify.error(getErrorMessage(err));
          this.refresh();
        },
      });
  }
}
