import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTabsModule } from '@angular/material/tabs';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { Subject, catchError, filter, finalize, of, switchMap, tap } from 'rxjs';

import { getErrorMessage } from '../../core/api-error';
import { NotifyService } from '../../core/notify.service';
import { PagedResult } from '../../core/models';
import { DecisionDialogComponent, DecisionDialogData, DecisionDialogResult, DecisionChoice } from '../../shared/decision-dialog.component';
import { MoneyPipe } from '../../shared/money.pipe';
import { StatusBadgeComponent } from '../../shared/status-badge.component';
import { ClaimItemsListComponent } from '../expenses/claim-items-list.component';
import { ApprovalTimelineComponent } from '../travel-requests/approval-timeline.component';
import { ExpenseClaim } from '../expenses/expense.models';
import { ExpenseService } from '../expenses/expense.service';
import { ExchangeRatesComponent } from './exchange-rates.component';
import { PaymentDialogComponent, PaymentDialogData } from './payment-dialog.component';

@Component({
  selector: 'wf-finance',
  imports: [
    RouterLink,
    MatButtonModule,
    MatExpansionModule,
    MatIconModule,
    MatPaginatorModule,
    MatProgressSpinnerModule,
    MatTabsModule,
    MatTooltipModule,
    StatusBadgeComponent,
    ClaimItemsListComponent,
    ApprovalTimelineComponent,
    MoneyPipe,
    ExchangeRatesComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './finance.component.html',
  styleUrl: './finance.component.scss',
})
export class FinanceComponent {
  private readonly service = inject(ExpenseService);
  private readonly dialog = inject(MatDialog);
  private readonly notify = inject(NotifyService);

  // ── Review queue (FinanceReview) ──
  protected readonly reviewResult = signal<PagedResult<ExpenseClaim> | null>(null);
  protected readonly reviewPage = signal(0);
  protected readonly reviewPageSize = signal(10);
  protected readonly reviewLoading = signal(true);
  protected readonly reviewFailed = signal(false);
  protected readonly decidingId = signal<number | null>(null);

  // ── Ready to pay (Approved) ──
  protected readonly payResult = signal<PagedResult<ExpenseClaim> | null>(null);
  protected readonly payPage = signal(0);
  protected readonly payPageSize = signal(10);
  protected readonly payLoading = signal(true);
  protected readonly payFailed = signal(false);
  protected readonly payingId = signal<number | null>(null);

  protected readonly skeletons = [1, 2, 3];

  protected readonly reviewReload$ = new Subject<void>();
  protected readonly payReload$ = new Subject<void>();

  constructor() {
    this.reviewReload$
      .pipe(
        tap(() => { this.reviewLoading.set(true); this.reviewFailed.set(false); }),
        switchMap(() =>
          this.service.financeQueue({ status: 'FinanceReview', page: this.reviewPage() + 1, pageSize: this.reviewPageSize() }).pipe(
            catchError(() => { this.reviewFailed.set(true); return of(null); }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((r) => {
        this.reviewLoading.set(false);
        if (r) this.reviewResult.set(r);
      });

    this.payReload$
      .pipe(
        tap(() => { this.payLoading.set(true); this.payFailed.set(false); }),
        switchMap(() =>
          this.service.financeQueue({ status: 'Approved', page: this.payPage() + 1, pageSize: this.payPageSize() }).pipe(
            catchError(() => { this.payFailed.set(true); return of(null); }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((r) => {
        this.payLoading.set(false);
        if (r) this.payResult.set(r);
      });

    this.reviewReload$.next();
    this.payReload$.next();
  }

  protected reviewCount(): number { return this.reviewResult()?.totalCount ?? 0; }
  protected payCount(): number { return this.payResult()?.totalCount ?? 0; }

  protected reviewClaims(): ExpenseClaim[] { return this.reviewResult()?.items ?? []; }
  protected payClaims(): ExpenseClaim[] { return this.payResult()?.items ?? []; }

  protected onReviewPage(e: PageEvent): void {
    this.reviewPage.set(e.pageIndex);
    this.reviewPageSize.set(e.pageSize);
    this.reviewReload$.next();
  }

  protected onPayPage(e: PageEvent): void {
    this.payPage.set(e.pageIndex);
    this.payPageSize.set(e.pageSize);
    this.payReload$.next();
  }

  protected netPayableLabel(claim: ExpenseClaim): string {
    return claim.netPayable < 0 ? 'Employee owes' : 'Net payable';
  }

  protected netPayableAmount(claim: ExpenseClaim): number {
    return Math.abs(claim.netPayable);
  }

  protected decide(claim: ExpenseClaim, decision: DecisionChoice, event: Event): void {
    event.stopPropagation();
    const data: DecisionDialogData = {
      title: `${decision === 'Approved' ? 'Approve' : 'Reject'} ${claim.claimNumber}?`,
      subject: `${claim.employeeName ?? 'Employee'} · Net payable ${Math.abs(claim.netPayable).toLocaleString('en-IN', { style: 'currency', currency: 'INR' })}`,
      decision,
      hint: claim.hasPolicyViolation ? 'Note: policy violations were flagged on this claim.' : undefined,
    };

    this.dialog
      .open<DecisionDialogComponent, DecisionDialogData, DecisionDialogResult | null>(DecisionDialogComponent, { data, autoFocus: false })
      .afterClosed()
      .pipe(
        filter((r): r is DecisionDialogResult => !!r),
        tap(() => this.decidingId.set(claim.id)),
        switchMap((r) =>
          this.service.financeDecision(claim.id, { decision: r.decision, comments: r.comments }).pipe(
            finalize(() => this.decidingId.set(null)),
          ),
        ),
      )
      .subscribe({
        next: () => {
          this.reviewResult.update((res) =>
            res ? { ...res, items: res.items.filter((c) => c.id !== claim.id), totalCount: res.totalCount - 1 } : res,
          );
          this.notify.success(`${claim.claimNumber} ${decision === 'Approved' ? 'approved' : 'rejected'}.`);
        },
        error: (err) => {
          this.notify.error(getErrorMessage(err));
          this.reviewReload$.next();
        },
      });
  }

  protected recordPayment(claim: ExpenseClaim, event: Event): void {
    event.stopPropagation();
    const data: PaymentDialogData = { claim };

    this.dialog
      .open<PaymentDialogComponent, PaymentDialogData, ExpenseClaim | null>(PaymentDialogComponent, { data })
      .afterClosed()
      .subscribe((updated) => {
        if (updated) {
          this.payResult.update((res) =>
            res ? { ...res, items: res.items.filter((c) => c.id !== claim.id), totalCount: res.totalCount - 1 } : res,
          );
        }
      });
  }
}
